using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Dalamud.Memory;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Daedalus.Services.Party;

/// <summary>
/// Accepts party invites from LAN roster names by answering SelectYesno, only while solo.
/// Matches the EN-client prompt text.
/// </summary>
public sealed class PartyInviteAcceptService
{
    // The dialog can drop the first callback while it animates in, so retries are paced.
    private const int MaxCallbackAttempts = 8;
    private const int CallbackRetryMs = 250;

    private static readonly Regex InvitePromptRegex =
        new("Join (?<name>.+?)'?s party\\?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly IGameGui _gameGui;
    private readonly IPluginLog _log;

    private string? _lastPromptInviter;
    private long _lastAttemptAt;
    private int _attempts;

    public PartyInviteAcceptService(IGameGui gameGui, IPluginLog log)
    {
        _gameGui = gameGui;
        _log = log;
    }

    /// <summary>Per-frame poll; <paramref name="rosterNames"/> is the whitelist of LAN roster character names.</summary>
    public unsafe void Update(bool enabled, bool inParty, IReadOnlyCollection<string> rosterNames)
    {
        if (!enabled || inParty || rosterNames.Count == 0)
        {
            _lastPromptInviter = null;
            _attempts = 0;
            return;
        }

        try
        {
            var addonPtr = _gameGui.GetAddonByName("SelectYesno", 1);
            if (addonPtr.Address == nint.Zero)
            {
                _lastPromptInviter = null;
                _attempts = 0;
                return;
            }

            var addon = (AddonSelectYesno*)addonPtr.Address;
            if (!addon->AtkUnitBase.IsVisible)
                return;

            var promptNode = addon->PromptText;
            if (promptNode == null)
                return;

            var textPtr = promptNode->NodeText.StringPtr;
            if (!textPtr.HasValue)
                return;

            var prompt = MemoryHelper.ReadSeStringNullTerminated(new IntPtr(textPtr.Value)).TextValue;
            var inviter = MatchInviter(prompt);
            if (inviter == null || !IsWhitelisted(inviter, rosterNames))
                return;

            var now = Environment.TickCount64;
            if (_lastPromptInviter != inviter)
            {
                _lastPromptInviter = inviter;
                _attempts = 0;
                _lastAttemptAt = 0;
                _log.Info($"Party invite from rostered toon '{inviter}' — auto-accepting");
            }

            if (_attempts >= MaxCallbackAttempts || now - _lastAttemptAt < CallbackRetryMs)
                return;

            _lastAttemptAt = now;
            _attempts++;

            // Yes is option 0: two Int(0) AtkValues, the shape the button itself submits.
            var values = stackalloc AtkValue[2];
            values[0] = default;
            values[1] = default;
            values[0].Type = AtkValueType.Int;
            values[0].Int = 0;
            values[1].Type = AtkValueType.Int;
            values[1].Int = 0;
            addon->AtkUnitBase.FireCallback(2, values);
        }
        catch (Exception ex)
        {
            _log.Debug(ex, "PartyInviteAcceptService.Update failed — will retry next frame");
        }
    }

    /// <summary>Returns the inviter name, or null when the prompt is not a party invite.</summary>
    internal static string? MatchInviter(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return null;

        var match = InvitePromptRegex.Match(prompt.Trim());
        return match.Success ? match.Groups["name"].Value.Trim() : null;
    }

    internal static bool IsWhitelisted(string inviter, IReadOnlyCollection<string> rosterNames)
    {
        foreach (var name in rosterNames)
        {
            if (name.Length > 0 && string.Equals(name, inviter, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
