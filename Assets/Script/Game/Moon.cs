using System;

[Flags]
public enum MoonUnlock : byte
{
    None = 0,
    Radio = 1 << 0,
    Bookshelf = 1 << 1,
    CrashedBell = 1 << 2,
    Stargazer = 1 << 3,
}

public sealed class Moon
{
    public readonly string Name;
    public readonly int Cost;
    public readonly MobDifficulty Difficulty;
    public readonly WorldDensity Loot;
    public readonly int EnemyTierOffset;
    public readonly MoonUnlock Unlock;
    public readonly string Flavor;

    public Moon(string name, int cost, MobDifficulty difficulty, WorldDensity loot, string flavor,
        MoonUnlock unlock = MoonUnlock.None, int enemyTierOffset = 0)
    {
        Name = name;
        Cost = cost;
        Difficulty = difficulty;
        Loot = loot;
        EnemyTierOffset = enemyTierOffset;
        Unlock = unlock;
        Flavor = flavor;
    }
}

public static class Moons
{
    private const int Unit = Item.ValueUnit;

    public static readonly Moon[] All =
    {
        new Moon("Shallows", 0, MobDifficulty.Normal, WorldDensity.Normal,
            "Where the light still reaches.\n\nDrowned meadows, warm silt, the bones of small things. The company calls this a kindness: a first landing, a shallow grave. Most delvers learn the bell's rhythm here and never think of it again."),
        new Moon("Trench", 10 * Unit, MobDifficulty.Normal, WorldDensity.Normal,
            "A seam in the sea floor that never closes.\n\nSomething down there still broadcasts — an old frequency, a voice reciting numbers that never quite repeat. Your radio has been humming it since you arrived. Now and then, it almost says a name.",
            MoonUnlock.Radio),
        new Moon("Bone Fen", 20 * Unit, MobDifficulty.Overwhelming, WorldDensity.Normal,
            "Peat, reeds, and the quiet industry of decay.\n\nThe books called the fen a graveyard. The books were being polite. Every shelf in the drowned library is a rib, and every rib is a door; the pages have long since become the mud.",
            MoonUnlock.Bookshelf, 1),
        new Moon("Abyssal Deep", 35 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush,
            "Below the last light.\n\nA bell fell here once, whole, and the deep kept it. Salvage crews still trade stories about the sound it makes when the current turns it over — and about the things that gather to listen.",
            MoonUnlock.CrashedBell, 2),
        new Moon("Lantern Reef", 50 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush,
            "An uncharted reef that only surfaces at the longest night.\n\nThe stargazer's chart marks it with a single lantern. The reef keeps its own light, they say, and lets no one leave the way they came.",
            MoonUnlock.Stargazer, 3),
    };
}

public static class MoonUnlocks
{
    public static string HintFor(MoonUnlock unlock) => unlock switch
    {
        MoonUnlock.Radio => "Tune an old radio.",
        MoonUnlock.Bookshelf => "Search a bookshelf.",
        MoonUnlock.CrashedBell => "Find the crashed bell.",
        MoonUnlock.Stargazer => "Ask a stargazer.",
        _ => "Unknown.",
    };
}
