namespace Daedalus.Rotation.Tank;

public interface ITankRotation : IRotation
{
    /// <summary>True when this tank holds the highest enmity on its target.</summary>
    bool IsMainTank { get; }

    /// <summary>Job gauge: Oath/Beast/Blood 0-100, or Gunbreaker cartridges 0-3.</summary>
    int GaugeValue { get; }
}
