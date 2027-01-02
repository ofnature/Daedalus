namespace Daedalus.Rotation.Common;

public interface IRangedDpsRotationContext : IRotationContext
{
    #region Combo State

    /// <summary>0 = no combo, 1+ = combo position.</summary>
    int ComboStep { get; }

    uint LastComboAction { get; }

    /// <summary>Seconds until the combo breaks.</summary>
    float ComboTimeRemaining { get; }

    #endregion
}
