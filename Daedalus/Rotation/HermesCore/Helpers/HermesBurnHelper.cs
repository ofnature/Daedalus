using Daedalus.Rotation.HermesCore.Context;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>With burst pooling off, nothing is held for raid burst alignment.</summary>
internal static class HermesBurnHelper
{
    public static bool ShouldPoolForRaidBurst(IHermesContext context)
        => context.Configuration.Ninja.EnableBurstPooling;
}
