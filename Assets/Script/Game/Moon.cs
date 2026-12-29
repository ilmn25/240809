public sealed class Moon
{
    public readonly string Name;
    public readonly int Cost;
    public readonly MobDifficulty Difficulty;
    public readonly WorldDensity Loot;
    public readonly int EnemyTierOffset;

    public Moon(string name, int cost, MobDifficulty difficulty, WorldDensity loot, int enemyTierOffset = 0)
    {
        Name = name;
        Cost = cost;
        Difficulty = difficulty;
        Loot = loot;
        EnemyTierOffset = enemyTierOffset;
    }
}

public static class Moons
{
    private const int Silver = Trade.CopperPerSilver;

    public static readonly Moon[] All =
    {
        new Moon("Shallows", 0, MobDifficulty.Normal, WorldDensity.Sparse),
        new Moon("Trench", 10 * Silver, MobDifficulty.Normal, WorldDensity.Normal),
        new Moon("Bone Fen", 20 * Silver, MobDifficulty.Overwhelming, WorldDensity.Normal, 1),
        new Moon("Abyssal Deep", 35 * Silver, MobDifficulty.Overwhelming, WorldDensity.Lush, 2),
    };
}
