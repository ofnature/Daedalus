namespace Daedalus.Services.Stats;

public interface IPlayerStatsService
{
    int GetMind();

    int GetDetermination();

    /// <summary>Weapon magic damage; estimated from level when the game value is unavailable.</summary>
    int GetWeaponDamage(int level);

    (int Mind, int Determination, int WeaponDamage) GetHealingStats(int level);
}
