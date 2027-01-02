using System.Collections.Generic;
using System.Globalization;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Manages BMR AI movement through a "Daedalus" autorotation preset; the per-GCD positional goes through a
/// transient strategy. Disabling only clears our own preset: external preset managers react to any other write.
/// All IPC is fail-open; results surface in <see cref="LastPushResult"/>.
/// </summary>
public sealed class BmrAiConfigService
{
    private const double MinPushIntervalSeconds = 0.25;

    private readonly IDalamudPluginInterface _pi;
    private readonly IBossModSafetyService _bmr;
    private readonly IPluginLog? _log;
    private readonly Daedalus.Services.Debug.DebugLogService? _debugLog;
    private readonly Dalamud.Plugin.Services.IDtrBar? _dtrBar;
    private readonly Dalamud.Plugin.Services.ICommandManager? _commandManager;

    private ICallGateSubscriber<List<string>, bool, List<string>>? _configIpc;
    private float? _appliedMaxDistance;
    private float? _appliedMinDistance;
    private ICallGateSubscriber<bool, object>? _pauseMovementIpc;
    private ICallGateSubscriber<string, bool, bool>? _presetCreateIpc;
    private ICallGateSubscriber<string, bool>? _presetSetActiveIpc;
    private ICallGateSubscriber<string>? _presetGetActiveIpc;
    private ICallGateSubscriber<bool>? _presetClearActiveIpc;
    private ICallGateSubscriber<string, string, string, string, bool>? _presetAddTransientIpc;

    private string? _appliedPresetJson;
    private string? _lastPositional;
    private System.DateTime _lastPushUtc = System.DateTime.MinValue;
    private bool _legacyConfigCleaned;
    private bool _aiPresetNameApplied;
    private bool _wasEnabled;

    // After this many foreign retakes of the preset slot we yield until the feature is re-toggled.
    private const int ContestedRetakeLimit = 3;
    private int _foreignRetakes;
    private bool _contested;

    private bool _aiEnforcedYieldLogged;

    /// <summary>Non-empty while the preset slot is yielded to a foreign manager.</summary>
    public string ContestedBy { get; private set; } = "";

    public BmrAiConfigService(IDalamudPluginInterface pi, IBossModSafetyService bmr, IPluginLog? log = null,
        Daedalus.Services.Debug.DebugLogService? debugLog = null,
        Dalamud.Plugin.Services.IDtrBar? dtrBar = null,
        Dalamud.Plugin.Services.ICommandManager? commandManager = null)
    {
        _pi = pi;
        _bmr = bmr;
        _log = log;
        _debugLog = debugLog;
        _dtrBar = dtrBar;
        _commandManager = commandManager;
    }

    // BMR has no IPC for "AI mode on". Its server info bar entry "bmr-ai" ("AI: On"/"AI: Off") is the only
    // source, and exists only while BMR's "Show DTR" toggle is on, so a missing entry reads as Unknown.

    public enum BmrAiMode { Unknown, On, Off }

    public BmrAiMode AiMode()
    {
        if (!_bmr.IsAvailable || _dtrBar == null)
            return BmrAiMode.Unknown;
        try
        {
            foreach (var entry in _dtrBar.Entries)
            {
                if (entry.Title != "bmr-ai")
                    continue;
                return ParseAiDtr(entry.Shown, entry.Text?.TextValue);
            }
        }
        catch (System.Exception ex)
        {
            _log?.Debug(ex, "[BmrAiConfigService] DTR read failed");
        }
        return BmrAiMode.Unknown;
    }

    internal static BmrAiMode ParseAiDtr(bool shown, string? text)
    {
        if (!shown || string.IsNullOrEmpty(text))
            return BmrAiMode.Unknown;
        if (text.EndsWith("On", System.StringComparison.Ordinal)) return BmrAiMode.On;
        if (text.EndsWith("Off", System.StringComparison.Ordinal)) return BmrAiMode.Off;
        return BmrAiMode.Unknown;
    }

    public readonly record struct Request(
        bool Enabled,
        uint JobId,
        PositionalType? RequiredPositional,
        float RangedStandDistance,
        float RangedMinDistance,
        bool BoundaryCampingActive = false,
        bool ForbiddenZonesLive = false,
        /// <summary>Slot writes happen only in combat: BMR re-evaluates the idle preset and reclaiming flickers it.</summary>
        bool InCombat = false);

    public bool BmrAvailable => _bmr.IsAvailable;
    public string LastPushResult { get; private set; } = "";

    public void Update(in Request req)
    {
        if (!req.Enabled)
        {
            if (_wasEnabled)
                RestoreAndReset();
            return;
        }

        if (!_bmr.IsAvailable)
        {
            LastPushResult = "BossMod Reborn not loaded";
            return;
        }

        EnsureSubscribers();
        _wasEnabled = true;

        // Resets raw AIConfig fields an older mode left set; runs at enable, never at disable.
        if (!_legacyConfigCleaned)
        {
            PushConfig("ForbidActions", "false");
            PushConfig("ManualTarget", "false");
            PushConfig("DesiredPositional", "Any");
            _legacyConfigCleaned = true;
        }

        // BMR's AI re-applies the persisted AIAutorotPresetName on every engage, so claim it once per enable.
        // The Configuration IPC rejects this field (it only exposes [PropertyDisplay] fields), hence the command.
        if (!_aiPresetNameApplied)
        {
            _aiPresetNameApplied = true;
            if (_commandManager is not null)
            {
                var ok = _commandManager.ProcessCommand($"/bmrai setpresetname {BmrAiConfigPolicy.PresetName}");
                LastPushResult = ok
                    ? $"claimed AI preset name \"{BmrAiConfigPolicy.PresetName}\" via /bmrai"
                    : "/bmrai command not found — is BossMod loaded?";
                _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                    ok ? Daedalus.Services.Debug.DebugLogSeverity.Info
                       : Daedalus.Services.Debug.DebugLogSeverity.Warning,
                    ok ? $"AI preset name claimed: /bmrai setpresetname {BmrAiConfigPolicy.PresetName}"
                       : "AI preset name claim failed — /bmrai handler not registered");
            }
        }

        // BMR re-evaluates the active preset while idle, and reclaiming it then makes it flicker.
        if (!req.InCombat)
            return;

        // Nothing legitimately changes faster than a GCD; a faster change is oscillation and waits a frame.
        var now = System.DateTime.UtcNow;
        if ((now - _lastPushUtc).TotalSeconds < MinPushIntervalSeconds)
            return;

        var pushed = false;

        // Pushed only on change: the IPC writes BMR's config file.
        var maxDistance = BmrAiConfigPolicy.ResolveMaxDistance(req.JobId, req.RangedStandDistance);
        var minDistance = BmrAiConfigPolicy.ResolveMinDistance(req.JobId, req.RangedMinDistance);
        if (_appliedMaxDistance != maxDistance)
        {
            PushConfig("MaxDistanceToTarget", maxDistance.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            _appliedMaxDistance = maxDistance;
            pushed = true;
        }

        if (_appliedMinDistance != minDistance)
        {
            PushConfig("MinDistance", minDistance.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            _appliedMinDistance = minDistance;
            pushed = true;
        }

        var json = BmrAiConfigPolicy.BuildPresetJson(
            BmrAiConfigPolicy.IsBacklineJob(req.JobId), req.RangedStandDistance);
        // After a plugin reload BMR usually still holds our preset: adopt it, since a redundant SetActive spams chat.
        if (_appliedPresetJson is null && ActivePresetName() == BmrAiConfigPolicy.PresetName)
            _appliedPresetJson = json;

        if (_appliedPresetJson != json)
        {
            if (CreatePreset(json) && ActivatePreset())
            {
                _appliedPresetJson = json;
                _lastPositional = null; // a new preset resets transient strategies
            }
            pushed = true;
        }
        else if (ActivePresetName() is var active && active != BmrAiConfigPolicy.PresetName)
        {
            if (_contested)
                return;

            if (BmrAiConfigPolicy.CountsAsForeignOwner(active))
            {
                // With BMR AI on, its AIManager re-applies its preset every frame and each SetActive resets BMR's
                // movement state, so yield at once without latching.
                if (AiMode() == BmrAiMode.On)
                {
                    LastPushResult = $"BMR AI is enforcing \"{active}\" — holding (no pulses while AI is on)";
                    if (!_aiEnforcedYieldLogged)
                    {
                        _aiEnforcedYieldLogged = true;
                        _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                            Daedalus.Services.Debug.DebugLogSeverity.Warning,
                            $"BMR AI on + preset \"{active}\" enforced — holding all SetActive pulses until the AI turns off");
                    }

                    return;
                }

                if (++_foreignRetakes >= ContestedRetakeLimit)
                {
                    _contested = true;
                    ContestedBy = active;
                    LastPushResult = $"preset slot contested by \"{active}\" — yielded";
                    _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                        Daedalus.Services.Debug.DebugLogSeverity.Warning,
                        $"BMR preset slot contested by \"{active}\" after {_foreignRetakes} retakes — yielding until Auto-Manage is re-toggled");
                    return;
                }
            }

            if (ActivatePreset())
                _lastPositional = null;
            pushed = true;
        }

        // Raw AIConfig positional is ignored while a preset is active. Held at Any during manual targeting,
        // where a fresh transient makes BMR steer under the player's hands.
        var positional = Daedalus.Services.Targeting.ManualControlGrace.IsActive
            ? "Any"
            : BmrAiConfigPolicy.ResolveDesiredPositional(
                req.JobId, req.RequiredPositional, req.BoundaryCampingActive, req.ForbiddenZonesLive);
        if (!BmrAiConfigPolicy.IsBacklineJob(req.JobId) && _lastPositional != positional)
        {
            if (SetTransientPositional(positional))
                _lastPositional = positional;
            pushed = true;
        }

        if (pushed)
            _lastPushUtc = now;
    }

    // Only releases our own preset slot; nothing else is written on disable.
    private void RestoreAndReset()
    {
        if (_bmr.IsAvailable && ActivePresetName() == BmrAiConfigPolicy.PresetName)
        {
            try
            {
                _presetClearActiveIpc?.InvokeFunc();
                LastPushResult = "preset released";
            }
            catch (System.Exception ex)
            {
                _log?.Debug(ex, "[BmrAiConfigService] Presets.ClearActive failed");
            }
        }
        _appliedPresetJson = null;
        // BMR keeps the distances; clearing the cache re-pushes them on the next enable.
        _appliedMaxDistance = null;
        _appliedMinDistance = null;
        _lastPositional = null;
        _lastPushUtc = System.DateTime.MinValue;
        _wasEnabled = false;
        _foreignRetakes = 0;
        _contested = false;
        _aiEnforcedYieldLogged = false;
        ContestedBy = "";
        _aiPresetNameApplied = false;
    }

    private bool CreatePreset(string json)
    {
        try
        {
            var ok = _presetCreateIpc?.InvokeFunc(json, true) ?? false; // overwrite: true
            LastPushResult = ok ? "preset created" : "Presets.Create rejected the Daedalus preset";
            if (!ok)
                _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                    Daedalus.Services.Debug.DebugLogSeverity.Warning,
                    "BMR rejected the Daedalus preset JSON");
            return ok;
        }
        catch (System.Exception ex)
        {
            LastPushResult = $"Presets.Create threw ({ex.Message})";
            _log?.Debug(ex, "[BmrAiConfigService] Presets.Create failed");
            return false;
        }
    }

    private bool ActivatePreset()
    {
        try
        {
            var ok = _presetSetActiveIpc?.InvokeFunc(BmrAiConfigPolicy.PresetName) ?? false;
            if (ok)
                LastPushResult = "preset active";
            return ok;
        }
        catch (System.Exception ex)
        {
            LastPushResult = $"Presets.SetActive threw ({ex.Message})";
            _log?.Debug(ex, "[BmrAiConfigService] Presets.SetActive failed");
            return false;
        }
    }

    /// <summary>Active BMR autorotation preset name, "" when none.</summary>
    public string ActivePresetName()
    {
        if (!_bmr.IsAvailable)
            return "";
        EnsureSubscribers();
        try { return _presetGetActiveIpc?.InvokeFunc() ?? ""; }
        catch { return ""; }
    }

    private bool SetTransientPositional(string positional)
    {
        try
        {
            return _presetAddTransientIpc?.InvokeFunc(
                BmrAiConfigPolicy.PresetName,
                BmrAiConfigPolicy.GoToPositionalModule,
                "Positional",
                positional) ?? false;
        }
        catch (System.Exception ex)
        {
            _log?.Debug(ex, "[BmrAiConfigService] Presets.AddTransientStrategy failed");
            return false;
        }
    }

    private void PushConfig(string field, string value)
    {
        try
        {
            var result = _configIpc?.InvokeFunc(new List<string> { "AIConfig", field, value }, false);
            // BMR returns error lines on failure; an empty list means success.
            if (result is { Count: > 0 })
            {
                LastPushResult = $"{field}={value}: {string.Join("; ", result)}";
                _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                    Daedalus.Services.Debug.DebugLogSeverity.Warning,
                    $"BMR config push rejected: {field}={value} — {string.Join("; ", result)}");
            }
            else
            {
                LastPushResult = $"{field}={value}: ok";
            }
        }
        catch (System.Exception ex)
        {
            LastPushResult = $"{field}={value}: IPC threw ({ex.Message})";
            _log?.Debug(ex, "[BmrAiConfigService] Failed to push AIConfig.{Field}={Value}", field, value);
            _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                Daedalus.Services.Debug.DebugLogSeverity.Error,
                $"BMR config push failed: {field}={value} — IPC threw ({ex.Message})");
        }
    }

    private void EnsureSubscribers()
    {
        _configIpc ??= _pi.GetIpcSubscriber<List<string>, bool, List<string>>("BossMod.Configuration");
        _pauseMovementIpc ??= _pi.GetIpcSubscriber<bool, object>("BossMod.AI.PauseMovement");
        _presetCreateIpc ??= _pi.GetIpcSubscriber<string, bool, bool>("BossMod.Presets.Create");
        _presetSetActiveIpc ??= _pi.GetIpcSubscriber<string, bool>("BossMod.Presets.SetActive");
        _presetGetActiveIpc ??= _pi.GetIpcSubscriber<string>("BossMod.Presets.GetActive");
        _presetClearActiveIpc ??= _pi.GetIpcSubscriber<bool>("BossMod.Presets.ClearActive");
        _presetAddTransientIpc ??= _pi.GetIpcSubscriber<string, string, string, string, bool>("BossMod.Presets.AddTransientStrategy");
    }

    /// <summary>
    /// Pauses BMR AI movement for a hardcast raise: BMR's micro-follow otherwise keeps the player moving and the cast
    /// never starts. Edge-toggled off <see cref="Daedalus.Services.Positional.RaiseCastHold"/>.
    /// </summary>
    public void SetAiMovementPaused(bool paused)
    {
        if (!_bmr.IsAvailable)
            return;
        EnsureSubscribers();
        try
        {
            _pauseMovementIpc?.InvokeAction(paused);
            _debugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                Daedalus.Services.Debug.DebugLogSeverity.Info,
                paused ? "BMR AI movement PAUSED (hardcast raise hold)" : "BMR AI movement resumed");
        }
        catch (System.Exception ex)
        {
            _log?.Debug(ex, "[BmrAiConfigService] AI.PauseMovement failed");
        }
    }
}
