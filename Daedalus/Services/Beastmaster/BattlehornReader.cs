using System;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.ArtemisCore.Helpers;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Reads the three Battlehorn slots from <c>ActionManager.BeastmasterPets</c>, a
/// <c>FixedSizeArray3&lt;byte&gt;</c> at 0x184 that ClientStructs documents as XBMPet row ids.
/// Names are left blank: the only sheet naming XBMPet columns is Lumina's experimental one.
/// An occupied slot without a name is enough for the once-per-summon rules.
/// </summary>
public sealed class BattlehornReader
{
    private readonly IPluginLog? _log;
    private bool _faulted;

    public BattlehornReader(IPluginLog? log = null) => _log = log;

    /// <summary>
    /// False when the read was not possible; the state is then left alone so a failure during a
    /// zone change does not clear a good roster.
    /// </summary>
    public unsafe bool TryRead(ArtemisBattlehornState state)
    {
        if (_faulted)
            return false;

        try
        {
            var manager = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.Instance();
            if (manager is null)
                return false;

            var pets = manager->BeastmasterPets;
            if (pets.Length < ArtemisBattlehornState.SlotCount)
                return false;

            state.SetRoster(
                MakeSlot(pets[0]),
                MakeSlot(pets[1]),
                MakeSlot(pets[2]));
            return true;
        }
        catch (Exception ex)
        {
            // A struct read that throws will throw every frame, so warn once and stop.
            _faulted = true;
            _log?.Warning(ex, "[Battlehorn] read failed — roster reporting disabled this session");
            return false;
        }
    }

    /// <summary><c>XBMManager.IsPetUnlocked</c> takes an XBMPet row id, the same ids this reader returns.</summary>
    public unsafe bool? IsPetUnlocked(uint petRowId)
    {
        if (petRowId == 0)
            return null;

        try
        {
            var manager = FFXIVClientStructs.FFXIV.Client.Game.XBMManager.Instance();
            if (manager is null)
                return null;

            // DataState values: None=0, Requested=1, Received=3.
            if (manager->State != FFXIVClientStructs.FFXIV.Client.Game.XBMManager.DataState.Received)
                return null;

            return manager->IsPetUnlocked(petRowId);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Beasts in the Master's Bestiary; null until loaded.</summary>
    public unsafe int? UnlockedCount()
    {
        try
        {
            var manager = FFXIVClientStructs.FFXIV.Client.Game.XBMManager.Instance();
            if (manager is null)
                return null;

            return manager->State == FFXIVClientStructs.FFXIV.Client.Game.XBMManager.DataState.Received
                ? manager->NumUnlockedPets
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static BattlehornSlot MakeSlot(byte petRowId) =>
        petRowId == 0
            ? BattlehornSlot.Empty
            : new BattlehornSlot(petRowId, string.Empty, Daedalus.Data.BeastClassification.Unknown);
}
