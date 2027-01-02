using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>One frame of the Beastmaster job gauge, copied out of the game; when present, inference stands down.</summary>
/// <param name="Tp">The beastmaster's TP, 0-250. The axes need 100 and spend all of it.</param>
/// <param name="PetTp">The familiar's TP, 0-250. Trick needs 100.</param>
/// <param name="PetTpAtLastUse">Familiar TP when Trick was last used (the game keeps it for the potency readout).</param>
/// <param name="ActiveBattlehorn">Raw byte. Shown, not acted on: its numbering (0- or 1-based, what "none" is) is unverified.</param>
/// <param name="ComboState">Raw byte. Shown, not acted on: meaning unverified.</param>
/// <param name="Affinity">What is lit on the Inner Compass: one of the four Hearts, Sunstrider, Moonstalker, or None.</param>
/// <param name="ChainCount">Instinctual skills in the current chain.</param>
/// <param name="KinshipBattlehorn">Raw nibble. Shown only.</param>
/// <param name="KinshipClassification">Raw nibble. Shown only.</param>
/// <param name="NaturalInstinct">Blue diamonds, 0-3. Rallying Cheer spends them.</param>
/// <param name="MasteredInstinct">Yellow diamonds, 0-3. Rally spends them.</param>
public readonly record struct ArtemisGauge(
    int Tp,
    int PetTp,
    int PetTpAtLastUse,
    int ActiveBattlehorn,
    int ComboState,
    InstinctAffinity Affinity,
    int ChainCount,
    int KinshipBattlehorn,
    int KinshipClassification,
    int NaturalInstinct,
    int MasteredInstinct)
{
    /// <summary>Minimum TP cost of every coloured axe, and of Trick on the familiar's bar.</summary>
    public const int MinSpendTp = 100;

    /// <summary>TP cost of the upgraded skills, and the cap of both bars.</summary>
    public const int MaxTp = 250;

    /// <summary>One of the four Hearts is lit: an instinctual skill went out inside the last seven seconds.</summary>
    public bool HasHeart => Affinity is InstinctAffinity.Volant or InstinctAffinity.Rampant
        or InstinctAffinity.Durant or InstinctAffinity.Eldritch;

    /// <summary>Half of the centre (Sunstrider or Moonstalker) is filled, waiting for the other.</summary>
    public bool HasHalf => Affinity is InstinctAffinity.Sunstrider or InstinctAffinity.Moonstalker;

    public string Describe()
        => $"TP {Tp} · pet TP {PetTp} · Mastered {MasteredInstinct} · Natural {NaturalInstinct} · "
           + $"lit {Affinity} · chain {ChainCount} · horn {ActiveBattlehorn} · combo {ComboState} · "
           + $"kinship {KinshipClassification}/{KinshipBattlehorn}";
}
