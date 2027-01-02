using System;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Helpers;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Copies the Beastmaster job gauge. The gauge area is a union shared by every job, so call this
/// only while the player is a Beastmaster.
/// </summary>
public sealed class BeastmasterGaugeReader
{
    private readonly IPluginLog? _log;
    private bool _faulted;

    public BeastmasterGaugeReader(IPluginLog? log = null) => _log = log;

    /// <summary>Null when unreadable, so the rotation falls back to inference instead of acting on zeroes.</summary>
    public unsafe ArtemisGauge? TryRead()
    {
        if (_faulted)
            return null;

        try
        {
            var manager = FFXIVClientStructs.FFXIV.Client.Game.JobGaugeManager.Instance();
            if (manager is null)
                return null;

            var gauge = manager->Beastmaster;
            return new ArtemisGauge(
                Tp: gauge.TPGauge,
                PetTp: gauge.PetTPGauge,
                PetTpAtLastUse: gauge.PetTPAtLastUse,
                ActiveBattlehorn: gauge.ActiveBattlehorn,
                ComboState: gauge.InstinctualComboState,
                Affinity: ToAffinity((byte)gauge.CurrentAffinity),
                ChainCount: gauge.ChainCount,
                KinshipBattlehorn: gauge.KinshipBattlehorn,
                KinshipClassification: gauge.KinshipClassification,
                NaturalInstinct: gauge.NaturalInstinct,
                MasteredInstinct: gauge.MasteredInstinct);
        }
        catch (Exception ex)
        {
            // A struct read that throws will throw every frame, so warn once and stop.
            _faulted = true;
            _log?.Warning(ex, "[Beastmaster] gauge read failed — falling back to inference this session");
            return null;
        }
    }

    /// <summary>
    /// <c>BeastmasterAffinity</c> and <see cref="InstinctAffinity"/> share numbers (None 0, Volant 1,
    /// Rampant 2, Durant 3, Eldritch 4, Sunstrider 5, Moonstalker 6); anything else reads as None.
    /// </summary>
    public static InstinctAffinity ToAffinity(byte raw)
        => raw <= (byte)InstinctAffinity.Moonstalker ? (InstinctAffinity)raw : InstinctAffinity.None;
}
