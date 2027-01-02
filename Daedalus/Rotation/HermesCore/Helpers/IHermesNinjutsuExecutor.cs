using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.HermesCore.Context;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>Ninjutsu execution modelled on RSR; covers the Ten Chi Jin track only.</summary>
public interface IHermesNinjutsuExecutor
{
    bool IsTcjStepPending { get; }

    void ResetTcjTrack();

    bool TryExecuteTenChiJin(IHermesContext context, IBattleChara? target, int enemyCount);
}
