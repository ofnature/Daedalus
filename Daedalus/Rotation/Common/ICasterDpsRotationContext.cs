namespace Daedalus.Rotation.Common;

public interface ICasterDpsRotationContext : IRotationContext
{
    #region Resource State

    int CurrentMp { get; }

    int MaxMp { get; }

    /// <summary>0.0 to 1.0.</summary>
    float MpPercent { get; }

    #endregion

    #region Cast State

    bool IsCasting { get; }

    /// <summary>Seconds.</summary>
    float CastRemaining { get; }

    /// <summary>True when the current cast is close enough to completion to move.</summary>
    bool CanSlidecast { get; }

    #endregion

    #region Instant Cast Buffs

    bool HasTriplecast { get; }

    int TriplecastStacks { get; }

    /// <summary>Any instant cast buff (Swiftcast, Triplecast, etc.).</summary>
    bool HasInstantCast { get; }

    #endregion
}
