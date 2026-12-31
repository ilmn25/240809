using System;
using UnityEngine;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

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
    public readonly int EnemyTier;
    public readonly MoonUnlock Unlock;
    public readonly string Flavor;
    public readonly WeatherPhenomena[] Weathers;

    public Moon(string name, int cost, MobDifficulty difficulty, WorldDensity loot, int enemyTier,
        string flavor, WeatherPhenomena[] weathers, MoonUnlock unlock = MoonUnlock.None)
    {
        Name = name;
        Cost = cost;
        Difficulty = difficulty;
        Loot = loot;
        EnemyTier = enemyTier;
        Weathers = weathers;
        Unlock = unlock;
        Flavor = flavor;
    }
}

public static class MoonEnemyPool
{
    private const float EasierFalloff = 0.55f;
    private const float HarderFalloff = 0.1f;
    private const float MinWeight = 0.02f;

    private static readonly (ID id, int tier, float weight)[] Catalog =
    {
        (ID.Thrall, 0, 1f), (ID.Undead, 0, 1f), (ID.Risen, 0, 0.8f), (ID.Mole, 0, 0.7f), (ID.MaggotEgg, 0, 0.6f),
        (ID.Slime, 1, 1f), (ID.BabySlime, 1, 1f), (ID.DemonEye, 1, 0.8f), (ID.Harpy, 1, 0.7f), (ID.Hornet, 1, 0.7f),
        (ID.Scavenger, 2, 1f), (ID.ScavengerArcher, 2, 0.8f), (ID.ScavengerScout, 2, 0.7f), (ID.Spider, 2, 0.8f),
        (ID.Latcher, 2, 0.7f), (ID.Tick, 2, 0.7f), (ID.Screamer, 2, 0.5f), (ID.Thief, 2, 0.5f), (ID.AllyLatcher, 2, 0.5f),
        (ID.Bloater, 3, 0.8f), (ID.Witnessed, 3, 0.7f), (ID.Watchdog, 3, 0.9f), (ID.Bear, 3, 0.7f), (ID.Viper, 3, 0.7f), (ID.HealerTotem, 3, 0.5f),
        (ID.Raider, 4, 0.9f), (ID.RaiderGuard, 4, 0.8f), (ID.Visitor, 4, 0.7f), (ID.Congregant, 4, 0.8f),
        (ID.Acolyte, 4, 0.8f), (ID.Heretic, 4, 0.7f), (ID.Cultist, 4, 0.7f),
        (ID.Vampire, 5, 0.7f),
    };

    private static readonly (ID id, int tier, float weight)[] Bosses =
    {
        (ID.Cyclops, 0, 1f), (ID.GiantWorm, 1, 1f), (ID.Bael, 2, 1f),
    };

    public static Pool For(Moon moon) => Build(Catalog, moon.EnemyTier);

    public static Pool BossesFor(Moon moon) => Build(Bosses, moon.EnemyTier);

    public static bool Allows(Moon moon, ID id)
    {
        foreach ((ID entry, int tier, _) in Catalog)
            if (entry == id) return tier <= moon.EnemyTier + 1;
        return true;
    }

    private static Pool Build((ID id, int tier, float weight)[] catalog, int moonTier)
    {
        Pool pool = WeightedPool.Of();
        foreach ((ID id, int tier, float weight) in catalog)
        {
            float scale = tier <= moonTier
                ? Mathf.Pow(EasierFalloff, moonTier - tier)
                : Mathf.Pow(HarderFalloff, tier - moonTier);
            float w = weight * scale;
            if (w >= MinWeight) pool.Add((id, w));
        }
        return pool;
    }
}

public static class Moons
{
    private const int Unit = Item.ValueUnit;

    public static readonly Moon[] All =
    {
        new Moon("Shallows", 0, MobDifficulty.Normal, WorldDensity.Normal, 0,
            "Where the light still reaches.\n\nDrowned meadows, warm silt, the bones of small things. The company calls this a kindness: a first landing, a shallow grave. Most delvers learn the bell's rhythm here and never think of it again.",
            new[] { WeatherPhenomena.None, WeatherPhenomena.Leaf, WeatherPhenomena.Rain }),
        new Moon("Trench", 10 * Unit, MobDifficulty.Normal, WorldDensity.Normal, 1,
            "A seam in the sea floor that never closes.\n\nSomething down there still broadcasts — an old frequency, a voice reciting numbers that never quite repeat. Your radio has been humming it since you arrived. Now and then, it almost says a name.",
            new[] { WeatherPhenomena.Rain, WeatherPhenomena.Storm, WeatherPhenomena.Wind | WeatherPhenomena.StrongWind },
            MoonUnlock.Radio),
        new Moon("Bone Fen", 20 * Unit, MobDifficulty.Overwhelming, WorldDensity.Normal, 2,
            "Peat, reeds, and the quiet industry of decay.\n\nThe books called the fen a graveyard. The books were being polite. Every shelf in the drowned library is a rib, and every rib is a door; the pages have long since become the mud.",
            new[] { WeatherPhenomena.Leaf | WeatherPhenomena.Wind, WeatherPhenomena.Rain, WeatherPhenomena.None },
            MoonUnlock.Bookshelf),
        new Moon("Abyssal Deep", 35 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush, 3,
            "Below the last light.\n\nA bell fell here once, whole, and the deep kept it. Salvage crews still trade stories about the sound it makes when the current turns it over — and about the things that gather to listen.",
            new[] { WeatherPhenomena.Storm, WeatherPhenomena.Wind | WeatherPhenomena.StrongWind, WeatherPhenomena.Rain },
            MoonUnlock.CrashedBell),
        new Moon("Lantern Reef", 50 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush, 4,
            "An uncharted reef that only surfaces at the longest night.\n\nThe stargazer's chart marks it with a single lantern. The reef keeps its own light, they say, and lets no one leave the way they came.",
            new[] { WeatherPhenomena.None, WeatherPhenomena.Wind, WeatherPhenomena.Storm, WeatherPhenomena.Snow },
            MoonUnlock.Stargazer),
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
