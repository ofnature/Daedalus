using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace Daedalus.Services;

/// <summary>Null-safe reads of game memory; every read returns 0, false or null when unavailable.</summary>
public static class SafeGameAccess
{
    // Player attributes are indices 0 to 73.
    private const int MaxAttributeIndex = 74;

    // Returns nint because a Func cannot return a pointer type.
    private static unsafe nint SafeGetInstance(
        Func<nint> getInstance,
        string typeName,
        IErrorMetricsService? errorMetrics)
    {
        try
        {
            var instance = getInstance();
            if (instance == 0)
                errorMetrics?.RecordError("SafeGameAccess", $"{typeName}.Instance() returned null");
            return instance;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", $"{typeName}.Instance() threw exception");
            return 0;
        }
    }

    public static unsafe ActionManager* GetActionManager(IErrorMetricsService? errorMetrics = null)
        => (ActionManager*)SafeGetInstance(() => (nint)ActionManager.Instance(), "ActionManager", errorMetrics);

    public static unsafe PlayerState* GetPlayerState(IErrorMetricsService? errorMetrics = null)
        => (PlayerState*)SafeGetInstance(() => (nint)PlayerState.Instance(), "PlayerState", errorMetrics);

    public static unsafe JobGaugeManager* GetJobGaugeManager(IErrorMetricsService? errorMetrics = null)
        => (JobGaugeManager*)SafeGetInstance(() => (nint)JobGaugeManager.Instance(), "JobGaugeManager", errorMetrics);

    public static unsafe InventoryManager* GetInventoryManager(IErrorMetricsService? errorMetrics = null)
        => (InventoryManager*)SafeGetInstance(() => (nint)InventoryManager.Instance(), "InventoryManager", errorMetrics);

    /// <returns>Lily count (0-3).</returns>
    public static unsafe int GetWhmLilyCount(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->WhiteMage.Lily;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read WHM Lily count");
            return 0;
        }
    }

    /// <returns>Blood Lily count (0-3).</returns>
    public static unsafe int GetWhmBloodLilyCount(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->WhiteMage.BloodLily;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read WHM Blood Lily count");
            return 0;
        }
    }

    /// <summary>Milliseconds elapsed toward the next Lily, which comes at 20000.</summary>
    public static unsafe int GetWhmLilyTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->WhiteMage.LilyTimer;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read WHM Lily timer");
            return 0;
        }
    }

    /// <returns>Oath Gauge value (0-100).</returns>
    public static unsafe int GetPldOathGauge(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Paladin.OathGauge;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PLD Oath Gauge");
            return 0;
        }
    }

    /// <returns>Beast Gauge value (0-100).</returns>
    public static unsafe int GetWarBeastGauge(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Warrior.BeastGauge;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read WAR Beast Gauge");
            return 0;
        }
    }

    /// <returns>Blood Gauge value (0-100).</returns>
    public static unsafe int GetDrkBloodGauge(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->DarkKnight.Blood;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRK Blood Gauge");
            return 0;
        }
    }

    /// <returns>Darkside timer in seconds.</returns>
    public static unsafe float GetDrkDarksideTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->DarkKnight.DarksideTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRK Darkside timer");
            return 0f;
        }
    }

    /// <summary>Dark Arts from a broken TBN shield, a gauge flag rather than a status.</summary>
    public static unsafe bool GetDrkHasDarkArts(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->DarkKnight.DarkArtsState != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRK Dark Arts state");
            return false;
        }
    }

    /// <returns>Cartridge count (0-3).</returns>
    public static unsafe int GetGnbCartridges(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Gunbreaker.Ammo;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read GNB Cartridges");
            return 0;
        }
    }

    #region Monk Gauge

    /// <returns>Chakra count (0-5).</returns>
    public static unsafe int GetMnkChakra(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Monk.Chakra;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MNK Chakra");
            return 0;
        }
    }

    /// <returns>Three Beast Chakra: 0 none, 1 Opo-opo, 2 Raptor, 3 Coeurl.</returns>
    public static unsafe byte[] GetMnkBeastChakra(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return new byte[3];

        try
        {
            var beastChakra = new byte[3];
            var gauge = jobGauge->Monk;
            beastChakra[0] = (byte)gauge.BeastChakra1;
            beastChakra[1] = (byte)gauge.BeastChakra2;
            beastChakra[2] = (byte)gauge.BeastChakra3;
            return beastChakra;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MNK Beast Chakra");
            return new byte[3];
        }
    }

    /// <returns>ClientStructs <c>NadiFlags</c> as a byte.</returns>
    public static unsafe byte GetMnkNadi(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Monk.Nadi;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MNK Nadi");
            return 0;
        }
    }

    public static unsafe bool HasMnkLunarNadi(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;
        try
        {
            return jobGauge->Monk.Nadi.HasFlag(NadiFlags.Lunar);
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MNK Lunar Nadi");
            return false;
        }
    }

    public static unsafe bool HasMnkSolarNadi(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;
        try
        {
            return jobGauge->Monk.Nadi.HasFlag(NadiFlags.Solar);
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MNK Solar Nadi");
            return false;
        }
    }

    public static unsafe int GetMnkBeastChakraCount(IErrorMetricsService? errorMetrics = null)
    {
        var beastChakra = GetMnkBeastChakra(errorMetrics);
        var count = 0;
        if (beastChakra[0] != 0) count++;
        if (beastChakra[1] != 0) count++;
        if (beastChakra[2] != 0) count++;
        return count;
    }

    #endregion

    #region Dragoon Gauge

    /// <returns>Firstmind's Focus count (0-2).</returns>
    public static unsafe int GetDrgFirstmindsFocus(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dragoon.FirstmindsFocusCount;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRG Firstmind's Focus");
            return 0;
        }
    }

    public static unsafe bool IsDrgLifeOfDragonActive(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->Dragoon.LotdTimer > 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRG Life of the Dragon state");
            return false;
        }
    }

    /// <returns>Life of the Dragon timer in seconds.</returns>
    public static unsafe float GetDrgLifeOfDragonTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Dragoon.LotdTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRG Life of the Dragon timer");
            return 0f;
        }
    }

    /// <returns>Eye count (0-2).</returns>
    public static unsafe int GetDrgEyeCount(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dragoon.EyeCount;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DRG Eye count");
            return 0;
        }
    }

    #endregion

    #region Ninja Gauge

    /// <returns>Ninki gauge value (0-100).</returns>
    public static unsafe int GetNinNinki(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Ninja.Ninki;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read NIN Ninki");
            return 0;
        }
    }

    /// <returns>Kazematoi stacks (0-5).</returns>
    public static unsafe int GetNinKazematoi(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Ninja.Kazematoi;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read NIN Kazematoi");
            return 0;
        }
    }

    #endregion

    #region Samurai Gauge

    /// <returns>Kenki gauge value (0-100).</returns>
    public static unsafe int GetSamKenki(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Samurai.Kenki;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SAM Kenki");
            return 0;
        }
    }

    /// <returns>Sen bits: Setsu 1, Getsu 2, Ka 4.</returns>
    public static unsafe byte GetSamSen(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Samurai.SenFlags;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SAM Sen");
            return 0;
        }
    }

    public static unsafe bool HasSamSetsu(IErrorMetricsService? errorMetrics = null)
    {
        var sen = GetSamSen(errorMetrics);
        return (sen & 0x01) != 0;
    }

    public static unsafe bool HasSamGetsu(IErrorMetricsService? errorMetrics = null)
    {
        var sen = GetSamSen(errorMetrics);
        return (sen & 0x02) != 0;
    }

    public static unsafe bool HasSamKa(IErrorMetricsService? errorMetrics = null)
    {
        var sen = GetSamSen(errorMetrics);
        return (sen & 0x04) != 0;
    }

    public static unsafe int GetSamSenCount(IErrorMetricsService? errorMetrics = null)
    {
        var sen = GetSamSen(errorMetrics);
        var count = 0;
        if ((sen & 0x01) != 0) count++; // Setsu
        if ((sen & 0x02) != 0) count++; // Getsu
        if ((sen & 0x04) != 0) count++; // Ka
        return count;
    }

    /// <returns>Meditation stacks (0-3).</returns>
    public static unsafe int GetSamMeditation(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Samurai.MeditationStacks;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SAM Meditation");
            return 0;
        }
    }

    #endregion

    #region Reaper Gauge

    /// <returns>Soul gauge value (0-100).</returns>
    public static unsafe int GetRprSoul(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Reaper.Soul;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RPR Soul");
            return 0;
        }
    }

    /// <returns>Shroud gauge value (0-100).</returns>
    public static unsafe int GetRprShroud(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Reaper.Shroud;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RPR Shroud");
            return 0;
        }
    }

    /// <returns>Lemure Shroud stacks (0-5).</returns>
    public static unsafe int GetRprLemureShroud(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Reaper.LemureShroud;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RPR Lemure Shroud");
            return 0;
        }
    }

    /// <returns>Void Shroud stacks (0-5).</returns>
    public static unsafe int GetRprVoidShroud(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Reaper.VoidShroud;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RPR Void Shroud");
            return 0;
        }
    }

    /// <returns>Enshroud timer in seconds, or 0 if not enshrouded.</returns>
    public static unsafe float GetRprEnshroudTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Reaper.EnshroudedTimeRemaining / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RPR Enshroud timer");
            return 0f;
        }
    }

    public static unsafe bool IsRprEnshrouded(IErrorMetricsService? errorMetrics = null)
    {
        return GetRprLemureShroud(errorMetrics) > 0 || GetRprEnshroudTimer(errorMetrics) > 0;
    }

    #endregion

    #region Viper Gauge

    /// <returns>Rattling Coil stacks (0-3).</returns>
    public static unsafe int GetVprRattlingCoilStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Viper.RattlingCoilStacks;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read VPR Rattling Coil");
            return 0;
        }
    }

    /// <returns>Anguine Tribute stacks (0-5).</returns>
    public static unsafe int GetVprAnguineTribute(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Viper.AnguineTribute;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read VPR Anguine Tribute");
            return 0;
        }
    }

    /// <returns>Serpent Offering gauge value (0-100).</returns>
    public static unsafe int GetVprSerpentOffering(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Viper.SerpentOffering;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read VPR Serpent Offering");
            return 0;
        }
    }

    /// <returns>The ClientStructs <c>DreadCombo</c> value.</returns>
    public static unsafe byte GetVprDreadCombo(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Viper.DreadCombo;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read VPR Dread Combo");
            return 0;
        }
    }

    /// <returns>The ClientStructs <c>SerpentCombo</c> value.</returns>
    public static unsafe byte GetVprSerpentCombo(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Viper.SerpentCombo;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read VPR Serpent Combo");
            return 0;
        }
    }

    /// <summary>Not a real timer: the gauge does not expose one, so this is a flat 10 while Anguine Tribute is above 0.</summary>
    public static unsafe float GetVprReawakenedTimer(IErrorMetricsService? errorMetrics = null)
    {
        var anguineTribute = GetVprAnguineTribute(errorMetrics);
        return anguineTribute > 0 ? 10f : 0f;
    }

    public static unsafe bool IsVprReawakened(IErrorMetricsService? errorMetrics = null)
    {
        return GetVprAnguineTribute(errorMetrics) > 0;
    }

    #endregion

    #region Machinist Gauge

    /// <returns>Heat gauge value (0-100).</returns>
    public static unsafe int GetMchHeat(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Machinist.Heat;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MCH Heat");
            return 0;
        }
    }

    /// <returns>Battery gauge value (0-100).</returns>
    public static unsafe int GetMchBattery(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Machinist.Battery;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MCH Battery");
            return 0;
        }
    }

    /// <returns>Overheated timer in seconds, or 0 if not overheated.</returns>
    public static unsafe float GetMchOverheatTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Machinist.OverheatTimeRemaining / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MCH Overheat timer");
            return 0f;
        }
    }

    public static unsafe bool IsMchOverheated(IErrorMetricsService? errorMetrics = null)
    {
        return GetMchOverheatTimer(errorMetrics) > 0;
    }

    /// <returns>Queen timer in seconds, or 0 if Queen not active.</returns>
    public static unsafe float GetMchQueenTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Machinist.SummonTimeRemaining / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MCH Queen timer");
            return 0f;
        }
    }

    public static unsafe bool IsMchQueenActive(IErrorMetricsService? errorMetrics = null)
    {
        return GetMchQueenTimer(errorMetrics) > 0;
    }

    /// <returns>Battery spent on the last Queen (50 to 100), or 0 when none was summoned.</returns>
    public static unsafe int GetMchLastQueenBattery(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Machinist.LastSummonBatteryPower;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read MCH Last Queen Battery");
            return 0;
        }
    }

    #endregion

    #region Bard Gauge

    /// <returns>Soul Voice gauge value (0-100).</returns>
    public static unsafe int GetBrdSoulVoice(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Bard.SoulVoice;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BRD Soul Voice");
            return 0;
        }
    }

    /// <returns>Song timer in seconds, or 0 if no song active.</returns>
    public static unsafe float GetBrdSongTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Bard.SongTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BRD Song timer");
            return 0f;
        }
    }

    /// <summary>Pitch Perfect stacks in Wanderer's Minuet, speed stacks in Army's Paeon.</summary>
    /// <returns>0 to 4.</returns>
    public static unsafe int GetBrdRepertoire(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Bard.Repertoire;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BRD Repertoire");
            return 0;
        }
    }

    /// <returns>0 none, 1 Mage's Ballad, 2 Army's Paeon, 3 Wanderer's Minuet.</returns>
    public static unsafe byte GetBrdCurrentSong(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            // The song is the low 2 bits of SongFlags.
            return (byte)((byte)jobGauge->Bard.SongFlags & 0x3);
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BRD Current Song");
            return 0;
        }
    }

    /// <summary>Coda in SongFlags: Mage's Ballad 16, Army's Paeon 32, Wanderer's Minuet 64.</summary>
    /// <returns>0 to 3.</returns>
    public static unsafe int GetBrdCodaCount(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            var count = 0;
            var flags = (byte)jobGauge->Bard.SongFlags;
            if ((flags & 16) != 0) count++; // MagesBalladCoda
            if ((flags & 32) != 0) count++; // ArmysPaeonCoda
            if ((flags & 64) != 0) count++; // WanderersMinuetCoda
            return count;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BRD Coda count");
            return 0;
        }
    }

    public static unsafe bool GetBrdHasMBCoda(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Bard.SongFlags & 16) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to check BRD MB Coda");
            return false;
        }
    }

    public static unsafe bool GetBrdHasAPCoda(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Bard.SongFlags & 32) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to check BRD AP Coda");
            return false;
        }
    }

    public static unsafe bool GetBrdHasWMCoda(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Bard.SongFlags & 64) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to check BRD WM Coda");
            return false;
        }
    }

    public static unsafe bool IsBrdSongActive(IErrorMetricsService? errorMetrics = null)
    {
        return GetBrdSongTimer(errorMetrics) > 0;
    }

    #endregion

    #region Dancer Gauge

    /// <returns>Esprit gauge value (0-100).</returns>
    public static unsafe int GetDncEsprit(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dancer.Esprit;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DNC Esprit");
            return 0;
        }
    }

    /// <returns>Feather count (0-4).</returns>
    public static unsafe int GetDncFeathers(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dancer.Feathers;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DNC Feathers");
            return 0;
        }
    }

    /// <summary>In Standard or Technical Step, read as the step list being filled.</summary>
    public static unsafe bool IsDncDancing(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->Dancer.DanceSteps[0] != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DNC Dancing state");
            return false;
        }
    }

    /// <returns>Zero-based, 0 to 3.</returns>
    public static unsafe int GetDncStepIndex(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dancer.StepIndex;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read DNC Step Index");
            return 0;
        }
    }

    /// <param name="index">0 to 3.</param>
    /// <returns>0 none, 1 Emboite, 2 Entrechat, 3 Jete, 4 Pirouette.</returns>
    public static unsafe byte GetDncDanceStep(int index, IErrorMetricsService? errorMetrics = null)
    {
        if (index < 0 || index > 3)
            return 0;

        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Dancer.DanceSteps[index];
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", $"Failed to read DNC Dance Step {index}");
            return 0;
        }
    }

    /// <summary>The next step to press, the one at the current step index.</summary>
    public static unsafe byte GetDncCurrentStep(IErrorMetricsService? errorMetrics = null)
    {
        var stepIndex = GetDncStepIndex(errorMetrics);
        return GetDncDanceStep(stepIndex, errorMetrics);
    }

    public static unsafe byte[] GetDncDanceSteps(IErrorMetricsService? errorMetrics = null)
    {
        var steps = new byte[4];
        for (int i = 0; i < 4; i++)
        {
            steps[i] = GetDncDanceStep(i, errorMetrics);
        }
        return steps;
    }

    /// <summary>Standard Step has 2 steps, Technical Step 4.</summary>
    public static unsafe int GetDncCompletedSteps(IErrorMetricsService? errorMetrics = null)
    {
        if (!IsDncDancing(errorMetrics))
            return 0;

        return GetDncStepIndex(errorMetrics);
    }

    #endregion

    #region Black Mage Gauge

    /// <returns>Astral Fire 1 to 3, Umbral Ice -1 to -3.</returns>
    public static unsafe int GetBlmElementStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->BlackMage.ElementStance;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Element Stacks");
            return 0;
        }
    }

    /// <returns>Element timer in seconds.</returns>
    public static unsafe float GetBlmElementTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->BlackMage.EnochianTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Element Timer");
            return 0f;
        }
    }

    /// <returns>Umbral Heart count (0-3).</returns>
    public static unsafe int GetBlmUmbralHearts(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->BlackMage.UmbralHearts;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Umbral Hearts");
            return 0;
        }
    }

    /// <returns>Polyglot stacks (0-3).</returns>
    public static unsafe int GetBlmPolyglotStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->BlackMage.PolyglotStacks;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Polyglot Stacks");
            return 0;
        }
    }

    /// <returns>Astral Soul stacks (0-6).</returns>
    public static unsafe int GetBlmAstralSoulStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->BlackMage.AstralSoulStacks;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Astral Soul Stacks");
            return 0;
        }
    }

    public static unsafe bool GetBlmHasParadox(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->BlackMage.ParadoxActive;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read BLM Paradox state");
            return false;
        }
    }

    public static unsafe bool IsBlmInAstralFire(IErrorMetricsService? errorMetrics = null)
    {
        var stacks = GetBlmElementStacks(errorMetrics);
        return stacks > 0;
    }

    public static unsafe bool IsBlmInUmbralIce(IErrorMetricsService? errorMetrics = null)
    {
        var stacks = GetBlmElementStacks(errorMetrics);
        return stacks < 0;
    }

    public static unsafe int GetBlmAstralFireStacks(IErrorMetricsService? errorMetrics = null)
    {
        var stacks = GetBlmElementStacks(errorMetrics);
        return stacks > 0 ? stacks : 0;
    }

    /// <returns>0 to 3, as a positive count.</returns>
    public static unsafe int GetBlmUmbralIceStacks(IErrorMetricsService? errorMetrics = null)
    {
        var stacks = GetBlmElementStacks(errorMetrics);
        return stacks < 0 ? -stacks : 0;
    }

    /// <summary>Same as <see cref="GetBlmElementTimer"/>.</summary>
    public static unsafe float GetBlmEnochianTimer(IErrorMetricsService? errorMetrics = null)
    {
        return GetBlmElementTimer(errorMetrics);
    }

    public static unsafe bool IsBlmEnochianActive(IErrorMetricsService? errorMetrics = null)
    {
        return GetBlmElementTimer(errorMetrics) > 0;
    }

    #endregion

    #region Summoner Gauge

    // ClientStructs AetherFlags bits.
    private const byte AetherflowMask = 0x03; // Bits 0-1 contain Aetherflow stacks (0-2)
    private const byte IfritReadyFlag = 0x04; // Bit 2
    private const byte TitanReadyFlag = 0x08; // Bit 3
    private const byte GarudaReadyFlag = 0x10; // Bit 4
    private const byte PhoenixReadyFlag = 0x20; // Bit 5

    /// <returns>Aetherflow stacks (0-2).</returns>
    public static unsafe int GetSmnAetherflowStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Summoner.AetherFlags & AetherflowMask;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Aetherflow Stacks");
            return 0;
        }
    }

    /// <returns>0 none, 1 Ifrit (Ruby), 2 Titan (Topaz), 3 Garuda (Emerald).</returns>
    public static unsafe int GetSmnAttunement(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (int)jobGauge->Summoner.AttunementType;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Attunement");
            return 0;
        }
    }

    /// <returns>Stacks left: Ruby starts at 2, Topaz and Emerald at 4.</returns>
    public static unsafe int GetSmnAttunementStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Summoner.AttunementCount;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Attunement Stacks");
            return 0;
        }
    }

    /// <returns>Attunement timer in seconds.</returns>
    public static unsafe float GetSmnAttunementTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Summoner.AttunementTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Attunement Timer");
            return 0f;
        }
    }

    /// <returns>Seconds left on the demi-summon.</returns>
    public static unsafe float GetSmnSummonTimer(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0f;

        try
        {
            return jobGauge->Summoner.SummonTimer / 1000f;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Summon Timer");
            return 0f;
        }
    }

    public static unsafe bool GetSmnIfritReady(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Summoner.AetherFlags & IfritReadyFlag) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Ifrit Ready");
            return false;
        }
    }

    public static unsafe bool GetSmnTitanReady(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Summoner.AetherFlags & TitanReadyFlag) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Titan Ready");
            return false;
        }
    }

    public static unsafe bool GetSmnGarudaReady(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Summoner.AetherFlags & GarudaReadyFlag) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Garuda Ready");
            return false;
        }
    }

    public static unsafe int GetSmnPrimalsAvailable(IErrorMetricsService? errorMetrics = null)
    {
        var count = 0;
        if (GetSmnIfritReady(errorMetrics)) count++;
        if (GetSmnTitanReady(errorMetrics)) count++;
        if (GetSmnGarudaReady(errorMetrics)) count++;
        return count;
    }

    /// <summary>True in the Bahamut phase, false in the Phoenix phase; the gauge alternates them.</summary>
    public static unsafe bool IsSmnBahamutReady(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Summoner.AetherFlags & PhoenixReadyFlag) == 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Bahamut Ready");
            return false;
        }
    }

    public static unsafe bool IsSmnPhoenixReady(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return ((byte)jobGauge->Summoner.AetherFlags & PhoenixReadyFlag) != 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read SMN Phoenix Ready");
            return false;
        }
    }

    public static unsafe bool IsSmnDemiSummonActive(IErrorMetricsService? errorMetrics = null)
    {
        return GetSmnSummonTimer(errorMetrics) > 0;
    }

    public static unsafe bool IsSmnAttuned(IErrorMetricsService? errorMetrics = null)
    {
        return GetSmnAttunement(errorMetrics) > 0 && GetSmnAttunementStacks(errorMetrics) > 0;
    }

    #endregion

    #region Red Mage Gauge

    /// <returns>Black Mana gauge value (0-100).</returns>
    public static unsafe int GetRdmBlackMana(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->RedMage.BlackMana;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RDM Black Mana");
            return 0;
        }
    }

    /// <returns>White Mana gauge value (0-100).</returns>
    public static unsafe int GetRdmWhiteMana(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->RedMage.WhiteMana;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RDM White Mana");
            return 0;
        }
    }

    /// <returns>Mana Stack count (0-3).</returns>
    public static unsafe int GetRdmManaStacks(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->RedMage.ManaStacks;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read RDM Mana Stacks");
            return 0;
        }
    }

    /// <summary>Black minus White mana.</summary>
    public static unsafe int GetRdmManaImbalance(IErrorMetricsService? errorMetrics = null)
    {
        var black = GetRdmBlackMana(errorMetrics);
        var white = GetRdmWhiteMana(errorMetrics);
        return black - white;
    }

    /// <summary>Both mana at 50 or more.</summary>
    public static unsafe bool CanRdmStartMeleeCombo(IErrorMetricsService? errorMetrics = null)
    {
        var black = GetRdmBlackMana(errorMetrics);
        var white = GetRdmWhiteMana(errorMetrics);
        return black >= 50 && white >= 50;
    }

    public static unsafe int GetRdmLowerMana(IErrorMetricsService? errorMetrics = null)
    {
        var black = GetRdmBlackMana(errorMetrics);
        var white = GetRdmWhiteMana(errorMetrics);
        return black < white ? black : white;
    }

    #endregion

    #region Pictomancer Gauge

    /// <returns>Palette gauge value (0-100).</returns>
    public static unsafe int GetPctPaletteGauge(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Pictomancer.PalleteGauge;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Palette Gauge");
            return 0;
        }
    }

    /// <returns>White Paint stacks (0-5).</returns>
    public static unsafe int GetPctWhitePaint(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return jobGauge->Pictomancer.Paint;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT White Paint");
            return 0;
        }
    }

    // The gauge has no black paint flag: black paint is Paint above 0 plus the Monochrome Tones status, derived in IrisContext.

    /// <returns>0 none, 1 Pom, 2 Wing, 3 Claw, 4 Maw.</returns>
    public static unsafe byte GetPctCreatureMotif(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            // CanvasFlags bits 0 to 3 are the creature parts.
            var flags = (byte)jobGauge->Pictomancer.CanvasFlags;
            if ((flags & 0x01) != 0) return 1; // Pom
            if ((flags & 0x02) != 0) return 2; // Wing
            if ((flags & 0x04) != 0) return 3; // Claw
            if ((flags & 0x08) != 0) return 4; // Maw
            return 0;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Creature Motif");
            return 0;
        }
    }

    public static unsafe bool GetPctHasCreatureCanvas(IErrorMetricsService? errorMetrics = null)
    {
        return GetPctCreatureMotif(errorMetrics) != 0;
    }

    public static unsafe bool GetPctHasWeaponCanvas(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->Pictomancer.WeaponMotifDrawn;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Weapon Canvas");
            return false;
        }
    }

    public static unsafe bool GetPctHasLandscapeCanvas(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return false;

        try
        {
            return jobGauge->Pictomancer.LandscapeMotifDrawn;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Landscape Canvas");
            return false;
        }
    }

    public static unsafe byte GetPctCreatureFlags(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Pictomancer.CreatureFlags;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Creature Flags");
            return 0;
        }
    }

    public static unsafe bool GetPctMogReady(IErrorMetricsService? errorMetrics = null)
    {
        return IsPctMogPortraitFlagSet(GetPctCreatureFlags(errorMetrics));
    }

    // ClientStructs CreatureFlags: Pom 1, Wings 2, Claw 4 are creature parts; Moogle portrait 16, Madeen portrait 32.
    internal static bool IsPctMogPortraitFlagSet(byte flags) => (flags & 0x10) != 0;

    internal static bool IsPctMadeenPortraitFlagSet(byte flags) => (flags & 0x20) != 0;

    public static unsafe bool GetPctMadeenReady(IErrorMetricsService? errorMetrics = null)
    {
        return IsPctMadeenPortraitFlagSet(GetPctCreatureFlags(errorMetrics));
    }

    public static unsafe bool CanPctUseSubtractivePalette(IErrorMetricsService? errorMetrics = null)
    {
        return GetPctPaletteGauge(errorMetrics) >= 50;
    }

    public static unsafe byte GetPctCanvasFlags(IErrorMetricsService? errorMetrics = null)
    {
        var jobGauge = GetJobGaugeManager(errorMetrics);
        if (jobGauge == null)
            return 0;

        try
        {
            return (byte)jobGauge->Pictomancer.CanvasFlags;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read PCT Canvas Flags");
            return 0;
        }
    }

    #endregion

    /// <returns>0 when no combo is active.</returns>
    public static unsafe uint GetComboAction(IErrorMetricsService? errorMetrics = null)
    {
        var actionManager = GetActionManager(errorMetrics);
        if (actionManager == null)
            return 0;

        try
        {
            return actionManager->Combo.Action;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read combo action");
            return 0;
        }
    }

    /// <returns>Seconds left, 0 when no combo is active.</returns>
    public static unsafe float GetComboTimer(IErrorMetricsService? errorMetrics = null)
    {
        var actionManager = GetActionManager(errorMetrics);
        if (actionManager == null)
            return 0f;

        try
        {
            return actionManager->Combo.Timer;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read combo timer");
            return 0f;
        }
    }

    /// <summary>Null when no countdown is showing; never throws.</summary>
    public static unsafe float? TryGetCountdownRemaining(IErrorMetricsService? errorMetrics = null)
    {
        try
        {
            var uiModule = (UIModule*)SafeGetInstance(() => (nint)UIModule.Instance(), "UIModule", errorMetrics);
            if (uiModule == null)
                return null;

            var agentModule = uiModule->GetAgentModule();
            if (agentModule == null)
                return null;

            var dialog = agentModule->GetAgentCountDownSettingDialog();
            if (dialog == null || !dialog->ShowingCountdown)
                return null;

            var remaining = dialog->TimeRemaining;
            return remaining > 0f ? remaining : null;
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", "Failed to read countdown timer");
            return null;
        }
    }

    /// <param name="attributeIndex">BaseParam index, for example 5 Mind, 44 Determination.</param>
    public static unsafe int GetPlayerAttribute(int attributeIndex, IErrorMetricsService? errorMetrics = null)
    {
        if (attributeIndex < 0 || attributeIndex >= MaxAttributeIndex)
        {
            errorMetrics?.RecordError("SafeGameAccess", $"Invalid attribute index {attributeIndex} (valid: 0-{MaxAttributeIndex - 1})");
            return 0;
        }

        var playerState = GetPlayerState(errorMetrics);
        if (playerState == null)
            return 0;

        try
        {
            return playerState->Attributes[attributeIndex];
        }
        catch
        {
            errorMetrics?.RecordError("SafeGameAccess", $"Failed to read player attribute {attributeIndex}");
            return 0;
        }
    }
}
