namespace Daedalus.Rotation.Common;

public interface IMeleeDpsRotationContext : IRotationContext
{
    #region Combo State

    /// <summary>0 = no combo, 1+ = combo position.</summary>
    int ComboStep { get; }

    uint LastComboAction { get; }

    /// <summary>Seconds until the combo breaks.</summary>
    float ComboTimeRemaining { get; }

    #endregion

    #region Positional State

    /// <summary>135 to 225 degrees.</summary>
    bool IsAtRear { get; }

    /// <summary>45 to 135 or 225 to 315 degrees.</summary>
    bool IsAtFlank { get; }

    bool TargetHasPositionalImmunity { get; }

    bool HasTrueNorth { get; }

    #endregion
}
