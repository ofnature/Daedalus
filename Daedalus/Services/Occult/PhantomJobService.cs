using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Services.Consumables;

namespace Daedalus.Services.Occult;

/// <summary>ActionId 0 is an empty slot.</summary>
public readonly record struct PhantomSlot(uint ActionId, string Name);

public readonly record struct PhantomItemCount(uint ItemId, string Name, uint Count);

public sealed record OccultProgression
{
    /// <summary>0 when unreadable.</summary>
    public required int KnowledgeLevel { get; init; }
    public required uint KnowledgeExp { get; init; }
    public required uint KnowledgeExpNeeded { get; init; }
    public required uint Silver { get; init; }
    public required uint Gold { get; init; }
}

public sealed record PhantomStateSnapshot
{
    public required bool InOccultCrescent { get; init; }
    public required ushort TerritoryId { get; init; }
    public required PhantomJob ActiveJob { get; init; }
    public required byte Level { get; init; }
    public required uint LevelStatusId { get; init; }
    public required IReadOnlyList<PhantomSlot> DutySlots { get; init; }
    public required IReadOnlyList<PhantomItemCount> Items { get; init; }
    public required OccultProgression? Progression { get; init; }

    /// <summary>
    /// 0 is not unlocked. Empty outside the zone or when the state is unavailable.
    /// </summary>
    public required IReadOnlyDictionary<PhantomJob, byte> JobLevels { get; init; }

    /// <summary>
    /// Critical Encounters that are not Inactive. Empty outside the zone.
    /// </summary>
    public required IReadOnlyList<CriticalEncounterState> ActiveCriticalEncounters { get; init; }
}

/// <summary>
/// Occult Crescent phantom-job reads. Native reads fail closed so a bad read never looks like a usable action.
/// </summary>
public sealed class PhantomJobService
{
    private const int DutySlotCount = 5;

    private readonly IClientState _clientState;
    private readonly IObjectTable _objectTable;
    private readonly IDataManager _dataManager;
    private readonly IInventoryProbe _inventoryProbe;
    private readonly IGameGui _gameGui;
    private readonly IPluginLog _log;

    private readonly Dictionary<uint, string> _actionNameCache = [];
    private readonly Dictionary<uint, string> _itemNameCache = [];
    private bool _slotReadFaulted;
    private bool _progressionReadFaulted;
    private bool _mkdInfoReadFaulted;
    private bool _criticalEncounterReadFaulted;

    public PhantomJobService(
        IClientState clientState,
        IObjectTable objectTable,
        IDataManager dataManager,
        IInventoryProbe inventoryProbe,
        IGameGui gameGui,
        IPluginLog log)
    {
        _clientState = clientState;
        _objectTable = objectTable;
        _dataManager = dataManager;
        _inventoryProbe = inventoryProbe;
        _gameGui = gameGui;
        _log = log;
    }

    public bool IsInOccultCrescent => PhantomJobData.OccultTerritoryIds.Contains((ushort)_clientState.TerritoryType);

    public bool IsInVariantDungeon => VariantActionData.VariantTerritoryIds.Contains((ushort)_clientState.TerritoryType);

    public bool PlayerHasStatus(uint statusId)
    {
        var player = _objectTable.LocalPlayer;
        if (player?.StatusList == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status != null && status.StatusId == statusId)
                return true;
        }

        return false;
    }

    /// <summary>Rewritten every frame; Debug tab readout.</summary>
    public string LayerLastEvent { get; set; } = "—";

    /// <summary>
    /// Every reason an action was refused this frame, not just the first.
    /// </summary>
    public IReadOnlyList<string> LayerBlockedReasons { get; set; } = [];

    /// <summary>Deliberate holds this frame (burst window, GCD reserved for a buff).</summary>
    public IReadOnlyList<string> LayerHoldReasons { get; set; } = [];

    /// <summary>
    /// Every phantom hard-cast is refused while true, and it is forced true while BMR AI or vNav steers.
    /// </summary>
    public bool LayerIsMoving { get; set; }

    /// <summary>
    /// Phantom Red Mage's Dualcast is up. Its status row (5438) is inferred by position, not linked in the sheets.
    /// </summary>
    public bool LayerDualcast { get; set; }

    /// <summary>
    /// What the phantom raise is doing, or why it is not.
    /// </summary>
    public string RaiseState { get; set; } = "—";

    /// <summary>Sticky, timestamped.</summary>
    public string LayerLastDispatch { get; set; } = "none yet";

    /// <summary>Rewritten every frame; Debug tab readout.</summary>
    public string VariantLastEvent { get; set; } = "—";

    /// <summary>Sticky, timestamped.</summary>
    public string VariantLastDispatch { get; set; } = "none yet";

    /// <summary>From the player's status stacks.</summary>
    public (PhantomJob Job, byte Level) GetActiveJob() => ResolveActiveJobFromPlayer();

    public unsafe bool IsSlotted(uint actionId)
    {
        try
        {
            for (ushort i = 0; i < DutySlotCount; i++)
            {
                if (FFXIVClientStructs.FFXIV.Client.Game.DutyActionManager.GetDutyActionId(i) == actionId)
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    public uint GetItemCount(uint itemId) => _inventoryProbe.GetItemCount(itemId);

    /// <summary>
    /// Raw ids, 0 for empty, empty array on read failure. Morphing actions need GetAdjustedActionId to match.
    /// </summary>
    public unsafe uint[] GetDutySlotIds()
    {
        try
        {
            var slots = new uint[DutySlotCount];
            for (ushort i = 0; i < DutySlotCount; i++)
                slots[i] = FFXIVClientStructs.FFXIV.Client.Game.DutyActionManager.GetDutyActionId(i);
            return slots;
        }
        catch
        {
            return Array.Empty<uint>();
        }
    }

    private readonly Dictionary<uint, Daedalus.Models.Action.ActionDefinition> _definitionCache = [];

    public Daedalus.Models.Action.ActionDefinition GetActionDefinition(PhantomActionDef def)
        => GetOrBuildDefinition(def.ActionId, def.Name);

    /// <summary>
    /// Cached; cast time, recast, range and GCD category come from the Action sheet.
    /// </summary>
    public Daedalus.Models.Action.ActionDefinition GetOrBuildDefinition(uint defActionId, string defName)
    {
        var def = (ActionId: defActionId, Name: defName);
        if (_definitionCache.TryGetValue(def.ActionId, out var cached))
            return cached;

        float castTime = 0f, recastTime = 2.5f, range = 0f, radius = 0f;
        var isGcd = false;
        var row = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(def.ActionId);
        if (row is { } action)
        {
            castTime = action.Cast100ms / 10f;
            recastTime = action.Recast100ms / 10f;
            range = action.Range < 0 ? 3f : action.Range;
            radius = action.EffectRange;
            // ActionCategory rows: 2 = Spell, 3 = Weaponskill (GCDs); 4 = Ability (oGCD).
            isGcd = action.ActionCategory.RowId is 2 or 3;
        }

        var built = new Daedalus.Models.Action.ActionDefinition
        {
            ActionId = def.ActionId,
            Name = def.Name,
            MinLevel = 1, // gated by phantom level
            Category = isGcd ? Daedalus.Models.Action.ActionCategory.GCD : Daedalus.Models.Action.ActionCategory.oGCD,
            TargetType = Daedalus.Models.Action.ActionTargetType.Self,
            // Occult Raise and Chemist Revive target the dead.
            CanTargetDead = def.ActionId is 49070 or 41634,
            CastTime = castTime,
            RecastTime = recastTime,
            Range = range,
            Radius = radius,
        };
        _definitionCache[def.ActionId] = built;
        return built;
    }

    /// <summary>
    /// Framework or draw thread only.
    /// </summary>
    public PhantomStateSnapshot GetSnapshot()
    {
        var territoryId = (ushort)_clientState.TerritoryType;
        var inZone = PhantomJobData.OccultTerritoryIds.Contains(territoryId);

        var (job, level) = ResolveActiveJobFromPlayer();

        return new PhantomStateSnapshot
        {
            InOccultCrescent = inZone,
            TerritoryId = territoryId,
            ActiveJob = job,
            Level = level,
            LevelStatusId = PhantomJobData.GetLevelStatusId(job),
            DutySlots = inZone ? ReadDutySlots() : Array.Empty<PhantomSlot>(),
            Items = inZone ? ReadItemCounts() : Array.Empty<PhantomItemCount>(),
            Progression = inZone ? ReadProgression() : null,
            JobLevels = inZone ? ReadAllJobLevels() : new Dictionary<PhantomJob, byte>(),
            ActiveCriticalEncounters = inZone ? ReadActiveCriticalEncounters() : [],
        };
    }

    /// <summary>
    /// CEs are dynamic events on the Occult director, not FATEs.
    /// </summary>
    private unsafe IReadOnlyList<CriticalEncounterState> ReadActiveCriticalEncounters()
    {
        var result = new List<CriticalEncounterState>();
        try
        {
            var director = FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.PublicContentOccultCrescent.GetInstance();
            if (director == null)
                return result;

            foreach (var dynamicEvent in director->DynamicEventContainer.Events)
            {
                var state = dynamicEvent.State;
                if (state == FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.DynamicEventState.Inactive)
                    continue;

                var name = dynamicEvent.Name.ToString();
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                // MaxParticipants2 is what the CE HUD shows; MaxParticipants reads 0 for some encounters.
                var cap = dynamicEvent.MaxParticipants2 != 0
                    ? dynamicEvent.MaxParticipants2
                    : dynamicEvent.MaxParticipants;

                // SecondsLeft reads 0 during Register, so resolve against StartTimestamp.
                var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var secondsLeft = CriticalEncounterState.ResolveSecondsLeft(
                    dynamicEvent.SecondsLeft, dynamicEvent.StartTimestamp, nowUnix);

                result.Add(new CriticalEncounterState(
                    name,
                    (CriticalEncounterStage)(byte)state,
                    secondsLeft,
                    dynamicEvent.Participants,
                    cap,
                    dynamicEvent.Progress,
                    dynamicEvent.StartTimestamp));
            }
        }
        catch (Exception ex)
        {
            if (!_criticalEncounterReadFaulted)
            {
                _criticalEncounterReadFaulted = true;
                _log.Warning(ex, "PhantomJobService: critical encounter read failed");
            }
        }

        return result;
    }

    /// <summary>0 is not unlocked.</summary>
    private unsafe IReadOnlyDictionary<PhantomJob, byte> ReadAllJobLevels()
    {
        var result = new Dictionary<PhantomJob, byte>();
        try
        {
            var state = FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.PublicContentOccultCrescent.GetState();
            if (state == null)
                return result;

            var levels = state->SupportJobLevels;
            foreach (var entry in PhantomJobData.LevelStatuses)
            {
                var index = PhantomJobData.GetSupportJobRowIndex(entry.Key);
                if (index >= 0 && index < levels.Length)
                    result[entry.Key] = levels[index];
            }
        }
        catch (Exception ex)
        {
            if (!_progressionReadFaulted)
            {
                _progressionReadFaulted = true;
                _log.Warning(ex, "PhantomJobService: job level array read failed");
            }
        }

        return result;
    }

    private unsafe OccultProgression? ReadProgression()
    {
        try
        {
            var state = FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.PublicContentOccultCrescent.GetState();
            if (state == null)
                return null;

            // North Horn mints Obols, South Horn Pieces.
            var (silverId, goldId) = PhantomJobData.CurrencyItemIds((ushort)_clientState.TerritoryType);
            return new OccultProgression
            {
                KnowledgeLevel = ReadKnowledgeLevel(),
                KnowledgeExp = state->CurrentKnowledge,
                KnowledgeExpNeeded = state->NeededKnowledge,
                Silver = _inventoryProbe.GetItemCount(silverId),
                Gold = _inventoryProbe.GetItemCount(goldId),
            };
        }
        catch (Exception ex)
        {
            if (!_progressionReadFaulted)
            {
                _progressionReadFaulted = true;
                _log.Warning(ex, "PhantomJobService: OccultCrescentState read failed");
            }

            return null;
        }
    }

    private (PhantomJob Job, byte Level) ResolveActiveJobFromPlayer()
    {
        var player = _objectTable.LocalPlayer;
        if (player == null)
            return (PhantomJob.None, 0);

        var statuses = new List<(uint StatusId, byte Stacks)>();
        foreach (var status in player.StatusList)
        {
            if (status == null || status.StatusId == 0)
                continue;

            // Param is the stack count for stackable statuses.
            statuses.Add((status.StatusId, (byte)status.Param));
        }

        return PhantomJobData.ResolveActiveJob(statuses);
    }

    private unsafe IReadOnlyList<PhantomSlot> ReadDutySlots()
    {
        var slots = new PhantomSlot[DutySlotCount];
        try
        {
            for (ushort i = 0; i < DutySlotCount; i++)
            {
                var actionId = FFXIVClientStructs.FFXIV.Client.Game.DutyActionManager.GetDutyActionId(i);
                slots[i] = new PhantomSlot(actionId, actionId == 0 ? "—" : GetActionName(actionId));
            }

            _slotReadFaulted = false;
            return slots;
        }
        catch (Exception ex)
        {
            if (!_slotReadFaulted)
            {
                _slotReadFaulted = true;
                _log.Warning(ex, "PhantomJobService: duty action slot read failed");
            }

            return Array.Empty<PhantomSlot>();
        }
    }

    private IReadOnlyList<PhantomItemCount> ReadItemCounts()
    {
        var items = new PhantomItemCount[PhantomJobData.ConsumableItemIds.Count];
        for (var i = 0; i < items.Length; i++)
        {
            var itemId = PhantomJobData.ConsumableItemIds[i];
            items[i] = new PhantomItemCount(itemId, GetItemName(itemId), _inventoryProbe.GetItemCount(itemId));
        }

        return items;
    }

    // MKDInfo AtkValues: [5] knowledge level, [10] current support job row, [17] support job level.
    private const int MkdInfoKnowledgeLevelIndex = 5;
    private const int MaxPlausibleKnowledgeLevel = 99;

    /// <summary>
    /// From the MKDInfo HUD. The fallback is the director's GetMaxLevel(), which returns the current level
    /// (GetCurrentLevel() returns garbage; the vtable slots look shifted), range-checked.
    /// </summary>
    private unsafe int ReadKnowledgeLevel()
    {
        try
        {
            var addonPtr = _gameGui.GetAddonByName("MKDInfo", 1);
            if (addonPtr.Address != nint.Zero)
            {
                var addon = (FFXIVClientStructs.FFXIV.Component.GUI.AtkUnitBase*)addonPtr.Address;
                if (addon->AtkValuesCount > MkdInfoKnowledgeLevelIndex)
                {
                    var value = addon->AtkValues[MkdInfoKnowledgeLevelIndex];
                    var level = value.Type switch
                    {
                        FFXIVClientStructs.FFXIV.Component.GUI.AtkValueType.Int => value.Int,
                        FFXIVClientStructs.FFXIV.Component.GUI.AtkValueType.UInt => (int)value.UInt,
                        _ => 0,
                    };
                    if (level is > 0 and <= MaxPlausibleKnowledgeLevel)
                        return level;
                }
            }

            var director = FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.PublicContentOccultCrescent.GetInstance();
            if (director != null)
            {
                var level = (int)director->GetMaxLevel();
                if (level is > 0 and <= MaxPlausibleKnowledgeLevel)
                    return level;
            }

            return 0;
        }
        catch (Exception ex)
        {
            if (!_mkdInfoReadFaulted)
            {
                _mkdInfoReadFaulted = true;
                _log.Warning(ex, "PhantomJobService: knowledge level read failed");
            }

            return 0;
        }
    }

    public string ResolveActionName(uint actionId) => GetActionName(actionId);

    private string GetActionName(uint actionId)
    {
        if (_actionNameCache.TryGetValue(actionId, out var cached))
            return cached;

        var name = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()
            ?.GetRowOrDefault(actionId)?.Name.ExtractText();
        var resolved = string.IsNullOrEmpty(name) ? $"Action#{actionId}" : name;
        _actionNameCache[actionId] = resolved;
        return resolved;
    }

    private string GetItemName(uint itemId)
    {
        if (_itemNameCache.TryGetValue(itemId, out var cached))
            return cached;

        var name = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Item>()
            ?.GetRowOrDefault(itemId)?.Name.ExtractText();
        var resolved = string.IsNullOrEmpty(name) ? $"Item#{itemId}" : name;
        _itemNameCache[itemId] = resolved;
        return resolved;
    }
}
