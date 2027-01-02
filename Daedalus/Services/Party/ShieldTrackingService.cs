using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Models;

namespace Daedalus.Services.Party;

/// <summary>Rescans party status lists each frame for shields and mitigation buffs.</summary>
public sealed class ShieldTrackingService : IShieldTrackingService
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;
    private readonly IPluginLog _log;

    // Keyed by entity id.
    private readonly Dictionary<uint, List<ShieldInfo>> _shields = new();

    private readonly Dictionary<uint, List<MitigationBuff>> _mitigations = new();

    private readonly HashSet<uint> _currentPartyIds = new(8);

    private readonly List<uint> _staleKeys = new(8);

    private static readonly HashSet<uint> ShieldStatusIdSet = new()
    {
        ShieldStatusIds.DivineBenison,
        ShieldStatusIds.Galvanize,
        ShieldStatusIds.Catalyze,
        ShieldStatusIds.SeraphicVeil,
        ShieldStatusIds.EukrasianDiagnosis,
        ShieldStatusIds.EukrasianPrognosis,
        ShieldStatusIds.Sheltron,
        ShieldStatusIds.HolySheltron,
        ShieldStatusIds.Bloodwhetting,
        ShieldStatusIds.StemTheTide,
        ShieldStatusIds.TheBlackestNight,
        ShieldStatusIds.HeartOfCorundum,
    };

    private static readonly HashSet<uint> MitigationStatusIdSet = new()
    {
        MitigationStatusIds.Rampart,
        MitigationStatusIds.Reprisal,
        MitigationStatusIds.Sentinel,
        MitigationStatusIds.HallowedGround,
        MitigationStatusIds.PassageOfArms,
        MitigationStatusIds.Vengeance,
        MitigationStatusIds.Holmgang,
        MitigationStatusIds.ShadowWall,
        MitigationStatusIds.DarkMind,
        MitigationStatusIds.LivingDead,
        MitigationStatusIds.WalkingDead,
        MitigationStatusIds.DarkMissionary,
        MitigationStatusIds.Oblation,
        MitigationStatusIds.Nebula,
        MitigationStatusIds.Superbolide,
        MitigationStatusIds.HeartOfLight,
        MitigationStatusIds.HeartOfStone,
        MitigationStatusIds.Temperance,
        MitigationStatusIds.Expedient,
        MitigationStatusIds.Kerachole,
        MitigationStatusIds.Taurochole,
        MitigationStatusIds.Holos,
        MitigationStatusIds.CollectiveUnconscious,
        MitigationStatusIds.Troubadour,
        MitigationStatusIds.Tactician,
        MitigationStatusIds.ShieldSamba,
        MitigationStatusIds.Magick_Barrier,
        MitigationStatusIds.Bloodwhetting,
    };

    private static readonly HashSet<uint> InvulnStatusIdSet = new()
    {
        MitigationStatusIds.HallowedGround,
        MitigationStatusIds.Holmgang,
        MitigationStatusIds.Superbolide,
        MitigationStatusIds.LivingDead,
        MitigationStatusIds.WalkingDead,
    };

    public ShieldTrackingService(IObjectTable objectTable, IPartyList partyList, IPluginLog log)
    {
        _objectTable = objectTable;
        _partyList = partyList;
        _log = log;
    }

    public void Update()
    {
        _currentPartyIds.Clear();
        foreach (var partyMember in _partyList)
        {
            if (partyMember?.GameObject is IBattleChara chara)
                _currentPartyIds.Add(chara.EntityId);
        }

        // Solo: the party list is empty, so the local player is tracked directly.
        var localPlayer = _objectTable.LocalPlayer;
        if (localPlayer != null && _partyList.Length == 0)
            _currentPartyIds.Add(localPlayer.EntityId);

        _staleKeys.Clear();
        foreach (var key in _shields.Keys)
        {
            if (!_currentPartyIds.Contains(key))
                _staleKeys.Add(key);
        }
        foreach (var key in _staleKeys)
        {
            _shields.Remove(key);
            _mitigations.Remove(key);
        }

        foreach (var entityId in _currentPartyIds)
        {
            if (_shields.TryGetValue(entityId, out var shieldList))
                shieldList.Clear();
            else
                _shields[entityId] = new List<ShieldInfo>();

            if (_mitigations.TryGetValue(entityId, out var mitList))
                mitList.Clear();
            else
                _mitigations[entityId] = new List<MitigationBuff>();
        }

        foreach (var partyMember in _partyList)
        {
            if (partyMember?.GameObject is not IBattleChara chara)
                continue;

            var entityId = chara.EntityId;

            if (chara.StatusList == null)
                continue;

            foreach (var status in chara.StatusList)
            {
                var statusId = status.StatusId;

                if (ShieldStatusIdSet.Contains(statusId))
                {
                    var shieldValue = EstimateShieldValue(statusId, chara);
                    _shields[entityId].Add(new ShieldInfo
                    {
                        TargetId = entityId,
                        StatusId = statusId,
                        ShieldValue = shieldValue,
                        RemainingDuration = status.RemainingTime,
                        SourceId = status.SourceId,
                        Name = GetShieldName(statusId),
                        IsPercentageBased = IsPercentageBasedShield(statusId)
                    });
                }

                if (MitigationStatusIdSet.Contains(statusId))
                {
                    var mitigationPercent = MitigationValues.GetMitigationPercent(statusId);
                    if (mitigationPercent > 0)
                    {
                        _mitigations[entityId].Add(new MitigationBuff
                        {
                            TargetId = entityId,
                            StatusId = statusId,
                            MitigationPercent = mitigationPercent,
                            RemainingDuration = status.RemainingTime,
                            SourceId = status.SourceId,
                            Name = MitigationValues.GetMitigationName(statusId),
                            IsSelfOnly = IsSelfOnlyMitigation(statusId)
                        });
                    }
                }
            }
        }

        if (localPlayer != null && _partyList.Length == 0)
        {
            var entityId = localPlayer.EntityId;

            if (localPlayer.StatusList != null)
            {
                foreach (var status in localPlayer.StatusList)
                {
                    var statusId = status.StatusId;

                    if (ShieldStatusIdSet.Contains(statusId))
                    {
                        var shieldValue = EstimateShieldValue(statusId, localPlayer);
                        _shields[entityId].Add(new ShieldInfo
                        {
                            TargetId = entityId,
                            StatusId = statusId,
                            ShieldValue = shieldValue,
                            RemainingDuration = status.RemainingTime,
                            SourceId = status.SourceId,
                            Name = GetShieldName(statusId),
                            IsPercentageBased = IsPercentageBasedShield(statusId)
                        });
                    }

                    if (MitigationStatusIdSet.Contains(statusId))
                    {
                        var mitigationPercent = MitigationValues.GetMitigationPercent(statusId);
                        if (mitigationPercent > 0)
                        {
                            _mitigations[entityId].Add(new MitigationBuff
                            {
                                TargetId = entityId,
                                StatusId = statusId,
                                MitigationPercent = mitigationPercent,
                                RemainingDuration = status.RemainingTime,
                                SourceId = status.SourceId,
                                Name = MitigationValues.GetMitigationName(statusId),
                                IsSelfOnly = IsSelfOnlyMitigation(statusId)
                            });
                        }
                    }
                }
            }
        }
    }

    // Divine Benison and The Blackest Night are true max-HP fractions; the potency-based shields are rough estimates.
    private int EstimateShieldValue(uint statusId, IBattleChara target)
    {
        var maxHp = (int)target.MaxHp;

        return statusId switch
        {
            ShieldStatusIds.DivineBenison => (int)(maxHp * 0.15f),

            ShieldStatusIds.Galvanize => (int)(maxHp * 0.10f),
            ShieldStatusIds.Catalyze => (int)(maxHp * 0.20f),
            ShieldStatusIds.SeraphicVeil => (int)(maxHp * 0.08f),

            ShieldStatusIds.EukrasianDiagnosis => (int)(maxHp * 0.18f),
            ShieldStatusIds.EukrasianPrognosis => (int)(maxHp * 0.10f),

            ShieldStatusIds.TheBlackestNight => (int)(maxHp * 0.25f),
            ShieldStatusIds.Bloodwhetting => (int)(maxHp * 0.04f),
            ShieldStatusIds.StemTheTide => (int)(maxHp * 0.04f),
            ShieldStatusIds.Sheltron => (int)(maxHp * 0.10f),
            ShieldStatusIds.HolySheltron => (int)(maxHp * 0.15f),
            ShieldStatusIds.HeartOfCorundum => (int)(maxHp * 0.10f),

            _ => (int)(maxHp * 0.10f)
        };
    }

    private static string GetShieldName(uint statusId) => statusId switch
    {
        ShieldStatusIds.DivineBenison => "Divine Benison",
        ShieldStatusIds.Aquaveil => "Aquaveil",
        ShieldStatusIds.Galvanize => "Galvanize",
        ShieldStatusIds.Catalyze => "Catalyze",
        ShieldStatusIds.SeraphicVeil => "Seraphic Veil",
        ShieldStatusIds.EukrasianDiagnosis => "Eukrasian Diagnosis",
        ShieldStatusIds.EukrasianPrognosis => "Eukrasian Prognosis",
        ShieldStatusIds.TheBlackestNight => "The Blackest Night",
        ShieldStatusIds.Bloodwhetting => "Bloodwhetting",
        ShieldStatusIds.Sheltron => "Sheltron",
        ShieldStatusIds.HolySheltron => "Holy Sheltron",
        ShieldStatusIds.HeartOfCorundum => "Heart of Corundum",
        _ => $"Shield ({statusId})"
    };

    private static bool IsPercentageBasedShield(uint statusId) => statusId switch
    {
        ShieldStatusIds.DivineBenison => true,
        ShieldStatusIds.TheBlackestNight => true,
        _ => false
    };

    private static bool IsSelfOnlyMitigation(uint statusId) => statusId switch
    {
        MitigationStatusIds.Rampart => true,
        MitigationStatusIds.Sentinel => true,
        MitigationStatusIds.Vengeance => true,
        MitigationStatusIds.ShadowWall => true,
        MitigationStatusIds.DarkMind => true,
        MitigationStatusIds.Nebula => true,
        MitigationStatusIds.HeartOfStone => true,
        MitigationStatusIds.Oblation => true,
        MitigationStatusIds.Taurochole => true,
        MitigationStatusIds.HallowedGround => true,
        MitigationStatusIds.Holmgang => true,
        MitigationStatusIds.Superbolide => true,
        MitigationStatusIds.LivingDead => true,
        _ => false
    };

    public IReadOnlyList<ShieldInfo> GetShields(uint targetId)
    {
        return _shields.TryGetValue(targetId, out var shields)
            ? shields
            : Array.Empty<ShieldInfo>();
    }

    public IReadOnlyList<MitigationBuff> GetMitigations(uint targetId)
    {
        return _mitigations.TryGetValue(targetId, out var mitigations)
            ? mitigations
            : Array.Empty<MitigationBuff>();
    }

    public int GetTotalShieldValue(uint targetId)
    {
        if (!_shields.TryGetValue(targetId, out var shields))
            return 0;

        var total = 0;
        foreach (var shield in shields)
            total += shield.ShieldValue;
        return total;
    }

    public float GetCombinedMitigation(uint targetId)
    {
        if (!_mitigations.TryGetValue(targetId, out var mitigations) || mitigations.Count == 0)
            return 0f;

        // Mitigations stack multiplicatively.
        var remainingDamage = 1f;
        foreach (var mit in mitigations)
        {
            remainingDamage *= (1f - mit.MitigationPercent);
        }

        return 1f - remainingDamage;
    }

    public uint GetEffectiveHp(uint targetId, uint currentHp)
    {
        var shieldValue = GetTotalShieldValue(targetId);
        return (uint)(currentHp + shieldValue);
    }

    public uint GetEffectiveHpWithPending(uint targetId, uint currentHp, int pendingHeals)
    {
        var shieldValue = GetTotalShieldValue(targetId);
        return (uint)Math.Max(0, currentHp + pendingHeals + shieldValue);
    }

    public bool HasAnyShield(uint targetId)
    {
        return _shields.TryGetValue(targetId, out var shields) && shields.Count > 0;
    }

    public bool HasShield(uint targetId, uint statusId)
    {
        if (!_shields.TryGetValue(targetId, out var shields))
            return false;

        foreach (var s in shields)
            if (s.StatusId == statusId)
                return true;
        return false;
    }

    public bool HasAnyMitigation(uint targetId)
    {
        return _mitigations.TryGetValue(targetId, out var mits) && mits.Count > 0;
    }

    public bool IsInvulnerable(uint targetId)
    {
        if (!_mitigations.TryGetValue(targetId, out var mitigations))
            return false;

        // Holmgang and Superbolide stop counting in their last seconds because they end with the tank at 1 HP.
        foreach (var m in mitigations)
            if (InvulnStatusIdSet.Contains(m.StatusId) && InvulnerabilityHealRule.StillSparesHealing(m.StatusId, m.RemainingDuration))
                return true;
        return false;
    }

    public IReadOnlyDictionary<uint, IReadOnlyList<ShieldInfo>> GetAllShields()
    {
        // Snapshot: the live lists are cleared and refilled every frame.
        var snapshot = new Dictionary<uint, IReadOnlyList<ShieldInfo>>(_shields.Count);
        foreach (var kvp in _shields)
        {
            snapshot[kvp.Key] = new List<ShieldInfo>(kvp.Value);
        }
        return snapshot;
    }

    public IReadOnlyDictionary<uint, IReadOnlyList<MitigationBuff>> GetAllMitigations()
    {
        var snapshot = new Dictionary<uint, IReadOnlyList<MitigationBuff>>(_mitigations.Count);
        foreach (var kvp in _mitigations)
        {
            snapshot[kvp.Key] = new List<MitigationBuff>(kvp.Value);
        }
        return snapshot;
    }

    public void Clear()
    {
        _shields.Clear();
        _mitigations.Clear();
    }
}
