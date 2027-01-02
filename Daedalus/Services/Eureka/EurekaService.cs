using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

namespace Daedalus.Services.Eureka;

/// <summary>
/// Reads elemental levels (<c>BattleChara.GetForayInfo</c>, as BossMod does) and the Magia Board, and keeps the board
/// turned with the game's /magiaauto. Inert outside Eureka.
/// </summary>
public sealed unsafe class EurekaService : IDisposable
{
    private static readonly TimeSpan SendEvery = TimeSpan.FromSeconds(3);
    private const int MaxRefusals = 5;

    private readonly Configuration _configuration;
    private readonly IClientState _clientState;
    private readonly ICondition _condition;
    private readonly IObjectTable _objectTable;
    private readonly IPluginLog _log;
    private readonly IChatGui _chatGui;

    private string? _sentAuto;
    private int _boardSignature = -1;
    private DateTime _nextSendUtc;
    private DateTime _arrivedUtc;
    private volatile bool _refused;
    private int _refusals;

    /// <summary>For the settings page's readout.</summary>
    public static EurekaService? Current { get; private set; }

    public EurekaService(
        Configuration configuration, IClientState clientState, ICondition condition, IObjectTable objectTable, IPluginLog log, IChatGui chatGui)
    {
        Current = this;
        _configuration = configuration;
        _clientState = clientState;
        _condition = condition;
        _objectTable = objectTable;
        _log = log;
        _chatGui = chatGui;
        _chatGui.ChatMessage += OnChatMessage;
    }

    public void Dispose() => _chatGui.ChatMessage -= OnChatMessage;

    private void OnChatMessage(Dalamud.Game.Chat.IHandleableChatMessage message)
    {
        try
        {
            if (_sentAuto != null && EurekaRules.IsMagiaAutoRefused(message.Message.TextValue))
                _refused = true;
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "EurekaService: chat check failed");
        }
    }

    public bool InEureka => EurekaRules.IsEurekaTerritory(_clientState.TerritoryType);

    public IPlayerCharacter? Player => _objectTable.LocalPlayer;

    /// <summary>Last sent this visit, or null.</summary>
    public string? MagiaAuto => _sentAuto;

    /// <summary>Null when it has none (0/0 outside Eureka).</summary>
    public static (byte Level, byte Element)? Foray(IGameObject? obj)
    {
        if (obj is not IBattleChara || obj.Address == IntPtr.Zero)
            return null;
        var info = ((BattleChara*)obj.Address)->GetForayInfo();
        if (info == null || (info->Level == 0 && info->Element == 0))
            return null;
        return (info->Level, info->Element);
    }

    /// <summary>Farm mode leaves such an enemy alone. Never true outside Eureka.</summary>
    public static bool TooHighToPull(IGameObject enemy, IPlayerCharacter player, EurekaConfig cfg)
        => Foray(enemy) is { } them && Foray(player) is { } me
           && EurekaRules.TooHighToPull(me.Level, them.Level, cfg.MaxLevelsAbove);

    /// <summary>Null outside Eureka.</summary>
    public (byte MagiaAether, byte Magicite, uint Exp, uint ExpNeeded, byte[] Placed)? Board()
    {
        if (!InEureka)
            return null;
        var state = PublicContentEureka.GetState();
        if (state == null)
            return null;
        return (state->MagiaAether, state->Magicite, state->CurrentExperience, state->NeededExperience,
            [state->Fire, state->Ice, state->Wind, state->Earth, state->Lightning, state->Water]);
    }

    /// <summary>Framework thread.</summary>
    public void Update(IPlayerCharacter? player, bool isTank)
    {
        try
        {
            if (player == null || !InEureka || _condition[ConditionFlag.BetweenAreas] || _condition[ConditionFlag.OccupiedInCutSceneEvent])
            {
                if (!InEureka)
                    _refusals = 0;

                // Resend after a zone change or cutscene; a new toon gets its board in the opening quest's cutscenes.
                _sentAuto = null;
                _arrivedUtc = default;

                return;
            }

            var now = DateTime.UtcNow;
            if (_arrivedUtc == default)
                _arrivedUtc = now;
            if (now - _arrivedUtc < EurekaRules.SettleAfterArrival)
                return;
            if (_refused)
            {
                // Limited per visit so a locked board does not fill the chat with errors.
                _refused = false;
                if (++_refusals <= MaxRefusals)
                {
                    _log.Info($"Eureka: the game refused /magiaauto {_sentAuto}; trying again shortly.");
                    _sentAuto = null;
                    _nextSendUtc = now + EurekaRules.RetryAfterRefusal;
                }
            }

            var signature = Board() is { } board ? EurekaRules.BoardSignature(board.Magicite, board.Placed) : -1;
            if (signature != _boardSignature)
            {
                _boardSignature = signature;
                _sentAuto = null;
            }

            var wanted = EurekaRules.WantedAuto(_configuration.Eureka.MagiaMode, isTank);
            if (wanted == null || wanted == _sentAuto || now < _nextSendUtc)
                return;

            _nextSendUtc = now + SendEvery;
            if (!GameTextCommand.Send($"/magiaauto {wanted}"))
                return;
            _sentAuto = wanted;
            _log.Info($"Eureka: Magia Board set to auto {wanted}");
            Daedalus.Rotation.Base.RotationServices.DebugLog?.Log(
                Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"[Eureka] Magia Board: /magiaauto {wanted}");
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "EurekaService: update failed");
        }
    }
}
