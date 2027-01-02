namespace Daedalus.Services.Debug;

/// <summary>
/// Unlock status of one ability the rotation expects at the current level. <see cref="Learned"/> false with the
/// level met usually means an uncompleted job quest.
/// </summary>
/// <param name="ViaUpgradeName">
/// Set when it counts as learned only through its usable upgrade (Gravity to Gravity II at 82) while its own quest
/// is not done; it is locked again when synced below <paramref name="ViaUpgradeLevel"/>.
/// </param>
public readonly record struct AbilityUnlockStatus(
    string Name, byte MinLevel, uint ActionId, bool Learned,
    string? UnlockQuest = null, string? ViaUpgradeName = null, byte ViaUpgradeLevel = 0);
