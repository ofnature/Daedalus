namespace Daedalus.Config;

public sealed class ConsumablesConfig
{
    /// <summary>Use combat tinctures in high-end content. Off by default: pots cost gil.</summary>
    public bool EnableAutoTincture { get; set; } = false;

    /// <summary>One chat warning per fight when auto-tincture is on but no matching tincture is held.</summary>
    public bool WarnOnEmptyInventory { get; set; } = true;

    /// <summary>Allow tinctures outside high-end zones. The high-end-only gate is the gil guard.</summary>
    public bool UseOutsideHighEnd { get; set; } = false;

    /// <summary>
    /// When every healer in the party is dead, hardcast Phoenix Down (item 4570, 8s cast, 15y) on the nearest
    /// dead healer. Tanks hold it unless they are the last one alive.
    /// </summary>
    public bool EnablePhoenixDown { get; set; } = false;

    /// <summary>
    /// Below <see cref="EtherMpThreshold"/>, drink the strongest ether held, stepping down as the better ones run
    /// out. For raise-heavy field content where raises outrun Lucid Dreaming.
    /// </summary>
    public bool EnableEthers { get; set; } = false;

    /// <summary>MP fraction below which an ether is drunk; under the Lucid threshold (0.70) so Lucid goes first.</summary>
    private float _etherMpThreshold = 0.35f;
    public float EtherMpThreshold
    {
        get => _etherMpThreshold;
        set => _etherMpThreshold = System.Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Warn in chat when ether stock is low (see EtherPolicy.RunningLowCount).</summary>
    public bool WarnOnLowEthers { get; set; } = true;

    /// <summary>
    /// In a deep dungeon, drink its regen potion (Sustaining / Empyrean / Orthos / Pilgrim's) when HP falls below
    /// <see cref="DeepDungeonPotionHpThreshold"/> in a fight.
    /// </summary>
    public bool EnableDeepDungeonPotions { get; set; } = false;

    private float _deepDungeonPotionHpThreshold = 0.5f;
    public float DeepDungeonPotionHpThreshold
    {
        get => _deepDungeonPotionHpThreshold;
        set => _deepDungeonPotionHpThreshold = System.Math.Clamp(value, 0f, 1f);
    }
}
