using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public sealed class StatusHelper : BaseStatusHelper
{
    public static class StatusIds
    {
        public const uint Aero = 143;
        public const uint AeroII = 144;
        public const uint Dia = 1871;

        // Medica II/III regen
        public const uint MedicaII = 150;
        public const uint MedicaIII = 3880;

        public const uint Raise = 148;

        public const uint Swiftcast = 167;
        public const uint ThinAir = 1217;
        public const uint Freecure = 155;
        public const uint SacredSight = 3879;
        public const uint Surecast = 160;
        public const uint LucidDreaming = 1204;

        public const uint DivineBenison = 1218;
        public const uint Aquaveil = 2708;
        public const uint Temperance = 1872;
        public const uint DivineGrace = 3881;
        public const uint PlenaryIndulgence = 1219;

        public const uint Regen = 158;
    }

    public static bool HasRegenActive(IBattleChara chara, out float remainingDuration)
    {
        return HasStatus(chara, StatusIds.Regen, out remainingDuration);
    }

    public static bool HasMedicaRegen(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == StatusIds.MedicaII || status.StatusId == StatusIds.MedicaIII)
                return true;
        }
        return false;
    }

    public static bool HasThinAir(IPlayerCharacter player) =>
        HasStatus(player, StatusIds.ThinAir);

    public static bool HasFreecure(IPlayerCharacter player) =>
        HasStatus(player, StatusIds.Freecure);

    /// <summary>Divine Grace enables Divine Caress.</summary>
    public static bool HasDivineGrace(IPlayerCharacter player) =>
        HasStatus(player, StatusIds.DivineGrace);

    /// <summary>Granted by Presence of Mind at level 92+.</summary>
    public static int GetSacredSightStacks(IPlayerCharacter player) =>
        GetStatusStacks(player, StatusIds.SacredSight);

    public static uint GetDotStatusId(byte playerLevel) =>
        playerLevel >= 72 ? StatusIds.Dia :
        playerLevel >= 46 ? StatusIds.AeroII :
        StatusIds.Aero;

    public static int GetBloodLilyCount() => SafeGameAccess.GetWhmBloodLilyCount();

    public static int GetLilyCount() => SafeGameAccess.GetWhmLilyCount();

    /// <summary>
    /// A Lily is gained every 20s in combat. Returns 20 when the timer reads 0, so an unknown
    /// timer never looks like an imminent overcap.
    /// </summary>
    public static float GetSecondsUntilNextLily()
    {
        var elapsedMs = SafeGameAccess.GetWhmLilyTimer();
        if (elapsedMs <= 0) return 20f;
        return Math.Max(0f, (20000 - elapsedMs) / 1000f);
    }
}
