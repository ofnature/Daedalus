using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Positional;

// Angles are degrees from the target's facing.
public enum PositionalType
{
    /// <summary>0-45 or 315-360 degrees.</summary>
    Front,

    /// <summary>45-135 or 225-315 degrees.</summary>
    Flank,

    /// <summary>135-225 degrees.</summary>
    Rear
}

public interface IPositionalService
{
    PositionalType GetPositional(IBattleChara player, IBattleChara target);

    bool IsAtRear(IBattleChara player, IBattleChara target);

    bool IsAtFlank(IBattleChara player, IBattleChara target);

    bool IsAtFront(IBattleChara player, IBattleChara target);

    /// <summary>True when the target has no positional weakness (no ring indicator).</summary>
    bool HasPositionalImmunity(IBattleChara target);
}
