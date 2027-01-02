using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Daedalus.Data;

namespace Daedalus.Services.Sage;

/// <summary>Sage Eukrasia and Zoe state. Eukrasian spells have a fixed 2.5 s GCD.</summary>
public sealed class EukrasiaStateService : IEukrasiaStateService
{
    public const float EukrasianGcd = 2.5f;

    private const float EukrasianDosisDurationSeconds = 30f;

    private DateTime _lastEukrasianDosisAppliedUtc = DateTime.MinValue;

    public bool IsEukrasiaActive(IPlayerCharacter player)
    {
        if (player == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.EukrasiaStatusId)
                return true;
        }

        return false;
    }

    public float GetEukrasiaRemaining(IPlayerCharacter player)
    {
        if (player == null)
            return 0f;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.EukrasiaStatusId)
                return status.RemainingTime;
        }

        return 0f;
    }

    /// <inheritdoc/>
    public void RecordEukrasianDosisApplied(ulong targetId)
    {
        _ = targetId;
        _lastEukrasianDosisAppliedUtc = DateTime.UtcNow;
    }

    /// <inheritdoc/>
    public float GetEstimatedDotRemainingSeconds()
    {
        if (_lastEukrasianDosisAppliedUtc == DateTime.MinValue)
            return 0f;

        var elapsed = (float)(DateTime.UtcNow - _lastEukrasianDosisAppliedUtc).TotalSeconds;
        return Math.Max(0f, EukrasianDosisDurationSeconds - elapsed);
    }

    /// <inheritdoc/>
    public void ResetDotTracking() => _lastEukrasianDosisAppliedUtc = DateTime.MinValue;

    public EukrasianSpellType? GetPredictedEukrasianSpell(EukrasianSpellType intendedSpell)
    {
        return intendedSpell switch
        {
            EukrasianSpellType.Diagnosis => EukrasianSpellType.EukrasianDiagnosis,
            EukrasianSpellType.Dosis => EukrasianSpellType.EukrasianDosis,
            EukrasianSpellType.Prognosis => EukrasianSpellType.EukrasianPrognosis,
            EukrasianSpellType.Dyskrasia => EukrasianSpellType.EukrasianDyskrasia,
            _ => null
        };
    }

    public bool ShouldUseEukrasia(IPlayerCharacter player, EukrasianSpellType intendedSpell)
    {
        if (intendedSpell is not (EukrasianSpellType.EukrasianDiagnosis or
            EukrasianSpellType.EukrasianDosis or
            EukrasianSpellType.EukrasianPrognosis or
            EukrasianSpellType.EukrasianDyskrasia))
        {
            return false;
        }

        return !IsEukrasiaActive(player);
    }

    /// <summary>Zoe: +50% potency on the next GCD heal.</summary>
    public bool IsZoeActive(IPlayerCharacter player)
    {
        if (player == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.ZoeStatusId)
                return true;
        }

        return false;
    }

    public float GetZoeRemaining(IPlayerCharacter player)
    {
        if (player == null)
            return 0f;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.ZoeStatusId)
                return status.RemainingTime;
        }

        return 0f;
    }
}

public enum EukrasianSpellType
{
    Diagnosis,

    EukrasianDiagnosis,

    Dosis,

    EukrasianDosis,

    Prognosis,

    EukrasianPrognosis,

    Dyskrasia,

    EukrasianDyskrasia
}

public interface IEukrasiaStateService
{
    bool IsEukrasiaActive(IPlayerCharacter player);

    float GetEukrasiaRemaining(IPlayerCharacter player);

    EukrasianSpellType? GetPredictedEukrasianSpell(EukrasianSpellType intendedSpell);

    bool ShouldUseEukrasia(IPlayerCharacter player, EukrasianSpellType intendedSpell);

    bool IsZoeActive(IPlayerCharacter player);

    float GetZoeRemaining(IPlayerCharacter player);

    /// <summary>Records an E.Dosis cast, as a fallback when the target's StatusList is stale.</summary>
    void RecordEukrasianDosisApplied(ulong targetId);

    /// <summary>Estimated seconds left on our last E.Dosis; 0 when none is tracked.</summary>
    float GetEstimatedDotRemainingSeconds();

    void ResetDotTracking();
}
