#if DEBUG
using System;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Records the reply to each Beastmaster <c>Gauge</c> cast. A cast is detected by Gauge's cooldown going from zero to
/// non-zero, which catches manual casts too; the reply is the first line in the window that
/// <see cref="GaugeScanParser.IsScanReply"/> accepts. The ledger itself is not DEBUG-gated, since auto-capture reads it.
/// </summary>
public sealed class GaugeScanWatcher : IDisposable
{
    /// <summary>How long after a Gauge cast a chat message is attributed to that scan.</summary>
    private const double WindowSeconds = 3.0;

    private readonly IChatGui _chatGui;
    private readonly IObjectTable _objectTable;
    private readonly IClientState _clientState;
    private readonly IDataManager _dataManager;
    private readonly Daedalus.Services.Action.IActionService _actionService;
    private readonly BeastCaptureLedger _ledger;
    private readonly Func<bool> _enabled;
    private readonly IPluginLog? _log;

    private bool _subscribed;
    private double _lastCooldown;
    private DateTime _windowOpenedUtc = DateTime.MinValue;
    private string _pendingTargetName = "";
    private int _pendingTargetLevel;
    private System.Numerics.Vector3 _pendingPosition;

    public string LastRawText { get; private set; } = "";

    public int ScansThisSession { get; private set; }

    /// <summary>Rows the phrase table corrected on load.</summary>
    public int RowsReparsedOnLoad { get; }

    public GaugeScanWatcher(
        IChatGui chatGui,
        IObjectTable objectTable,
        IClientState clientState,
        IDataManager dataManager,
        Daedalus.Services.Action.IActionService actionService,
        BeastCaptureLedger ledger,
        Func<bool> enabled,
        IPluginLog? log = null)
    {
        _chatGui = chatGui;
        _objectTable = objectTable;
        _clientState = clientState;
        _dataManager = dataManager;
        _actionService = actionService;
        _ledger = ledger;
        _enabled = enabled;
        _log = log;

        // Re-derive stored rows from their raw text against the current phrase table.
        RowsReparsedOnLoad = _ledger.Reparse(GaugeScanParser.Derive);
        if (RowsReparsedOnLoad > 0)
            _log?.Information("[GaugeScan] re-derived {Count} ledger row(s) from stored scan text", RowsReparsedOnLoad);

        _chatGui.ChatMessage += OnChatMessage;
        _subscribed = true;
    }

    /// <summary>Call once per frame.</summary>
    public void Tick()
    {
        try
        {
            _ledger.Tick();

            if (!_enabled())
                return;
            if (_objectTable.LocalPlayer is not { } player)
                return;
            if (player.ClassJob.RowId != JobRegistry.Beastmaster)
                return;

            var cooldown = _actionService.GetCooldownRemaining(BSTActions.Gauge.ActionId);

            if (_lastCooldown <= 0.01f && cooldown > 0.01f)
            {
                // Snapshot the target now; the player may retarget before the reply arrives.
                var target = player.TargetObject;
                _windowOpenedUtc = DateTime.UtcNow;
                _pendingTargetName = target?.Name.TextValue ?? "";
                _pendingTargetLevel = target is ICharacter c ? c.Level : 0;
                _pendingPosition = player.Position;
            }

            _lastCooldown = cooldown;
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[GaugeScan] tick failed");
        }
    }

    private void OnChatMessage(Dalamud.Game.Chat.IHandleableChatMessage message)
    {
        if (!_enabled())
            return;

        try
        {
            if (_windowOpenedUtc == DateTime.MinValue)
                return;
            if ((DateTime.UtcNow - _windowOpenedUtc).TotalSeconds > WindowSeconds)
                return;

            var text = message.Message?.TextValue ?? "";
            if (!GaugeScanParser.IsScanReply(text))
            {
                // Logged so a reply in an unseen vocabulary still shows in /xllog.
                if (!string.IsNullOrWhiteSpace(text))
                    _log?.Debug("[GaugeScan] ignored non-reply in scan window: {Text}", text);
                return;
            }

            Handle(text);
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[GaugeScan] chat handling failed");
        }
    }

    internal void Handle(string text)
    {
        var parsed = GaugeScanParser.Parse(text, _pendingTargetName);
        LastRawText = text;

        // The reply never names the beast, so without a target snapshot the sample is dropped.
        if (string.IsNullOrWhiteSpace(parsed.Name))
        {
            _log?.Information("[GaugeScan] no target name for scan reply: {Text}", text);
            return;
        }

        ScansThisSession++;
        _windowOpenedUtc = DateTime.MinValue;   // one reply per cast

        var kept = _ledger.Record(
            name: parsed.Name!,
            level: _pendingTargetLevel,
            difficulty: parsed.Difficulty,
            capturable: parsed.Capturable,
            territoryId: (ushort)_clientState.TerritoryType,
            territoryName: ResolveTerritoryName(),
            playerPosition: _pendingPosition,
            alreadyCaptured: parsed.AlreadyCaptured,
            rawText: text);

        _log?.Information(
            "[GaugeScan] {Name} lv{Level} {Tier} capturable={Cap} owned={Owned}{Dropped} — {Text}",
            parsed.Name, _pendingTargetLevel, parsed.Difficulty, parsed.Capturable, parsed.AlreadyCaptured,
            kept == null ? " (no pact — not recorded)" : "", text);
    }

    private string ResolveTerritoryName()
    {
        try
        {
            var row = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>()
                ?.GetRowOrDefault(_clientState.TerritoryType);
            return row?.PlaceName.ValueNullable?.Name.ExtractText() ?? "";
        }
        catch
        {
            return "";
        }
    }

    public void Dispose()
    {
        if (!_subscribed)
            return;

        try { _chatGui.ChatMessage -= OnChatMessage; }
        catch { /* shutting down */ }

        _subscribed = false;
        _ledger.Save();
    }
}
#endif
