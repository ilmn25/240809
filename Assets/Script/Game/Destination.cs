using System;
using UnityEngine;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

[Flags]
public enum DestinationUnlock : byte
{
    None = 0,
    Radio = 1 << 0,
    Bookshelf = 1 << 1,
    CrashedBell = 1 << 2,
    Stargazer = 1 << 3,
    TideChart = 1 << 4,
}

public sealed class Destination
{
    public readonly string Name;
    public readonly int Cost;
    public readonly MobDifficulty Difficulty;
    public readonly WorldDensity Loot;
    public readonly int EnemyTier;
    public readonly DestinationUnlock Unlock;
    public readonly string Flavor;
    public readonly WeatherPhenomena[] Weathers;

    public Destination(string name, int cost, MobDifficulty difficulty, WorldDensity loot, int enemyTier,
        string flavor, WeatherPhenomena[] weathers, DestinationUnlock unlock = DestinationUnlock.None)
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

    public WeatherPhenomena CurrentWeather
    {
        get
        {
            uint hash = 2166136261;
            for (int i = 0; i < Name.Length; i++)
            {
                hash ^= Name[i];
                hash *= 16777619;
            }
            return Weathers[(int)((hash & 0xFFFF) % Weathers.Length)];
        }
    }
}

public static class DestinationEnemyPool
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
        (ID.BellBomber, 3, 0.4f), (ID.BellDriller, 3, 0.4f),
    };

    private static readonly (ID id, int tier, float weight)[] Bosses =
    {
        (ID.Cyclops, 0, 1f), (ID.GiantWorm, 1, 1f), (ID.Bael, 2, 1f),
    };

    public static Pool For(Destination destination) => Build(Catalog, destination.EnemyTier);

    public static Pool BossesFor(Destination destination) => Build(Bosses, destination.EnemyTier);

    public static bool Allows(Destination destination, ID id)
    {
        foreach ((ID entry, int tier, _) in Catalog)
            if (entry == id) return tier <= destination.EnemyTier + 1;
        return true;
    }

    private static Pool Build((ID id, int tier, float weight)[] catalog, int destinationTier)
    {
        Pool pool = WeightedPool.Of();
        foreach ((ID id, int tier, float weight) in catalog)
        {
            float scale = tier <= destinationTier
                ? Mathf.Pow(EasierFalloff, destinationTier - tier)
                : Mathf.Pow(HarderFalloff, tier - destinationTier);
            float w = weight * scale;
            if (w >= MinWeight) pool.Add((id, w));
        }
        return pool;
    }
}

public static class Destinations
{
    private const int Unit = Item.ValueUnit;

    public static readonly Destination[] All =
    {
        new Destination("Shallows", 0, MobDifficulty.Moderate, WorldDensity.Standard, 0,
            "Where the light still reaches. Drowned meadows, warm silt: a first landing, a shallow grave.",
            new[] { WeatherPhenomena.Clear, WeatherPhenomena.Breeze, WeatherPhenomena.Rain }),
        new Destination("Trench", 5 * Unit, MobDifficulty.Moderate, WorldDensity.Standard, 1,
            "A seam in the sea floor that never closes. Something down there still broadcasts old numbers.",
            new[] { WeatherPhenomena.Rain, WeatherPhenomena.Storm, WeatherPhenomena.Wind | WeatherPhenomena.StrongWind, WeatherPhenomena.Umbra },
            DestinationUnlock.Radio),
        new Destination("Bone Fen", 10 * Unit, MobDifficulty.Overwhelming, WorldDensity.Standard, 2,
            "Peat, reeds, and decay. Every shelf in the drowned library is a rib, every page mud.",
            new[] { WeatherPhenomena.Breeze | WeatherPhenomena.Wind, WeatherPhenomena.Rain, WeatherPhenomena.Miasma, WeatherPhenomena.Clear },
            DestinationUnlock.Bookshelf),
        new Destination("Abyssal Deep", 15 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush, 3,
            "Below the last light. A bell fell whole here; the deep kept it, and things gather to listen.",
            new[] { WeatherPhenomena.Umbra, WeatherPhenomena.Storm, WeatherPhenomena.Wind | WeatherPhenomena.StrongWind, WeatherPhenomena.Rain },
            DestinationUnlock.CrashedBell),
        new Destination("Lantern Reef", 20 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush, 4,
            "An uncharted reef that surfaces at the longest night. It keeps its own light and lets none leave as they came.",
            new[] { WeatherPhenomena.Clear, WeatherPhenomena.Miasma, WeatherPhenomena.Wind, WeatherPhenomena.Storm, WeatherPhenomena.Snow },
            DestinationUnlock.Stargazer),
        new Destination("Tidewreck", 25 * Unit, MobDifficulty.Overwhelming, WorldDensity.Lush, 5,
            "A hull broken across a reef of black glass. The last crew to sail from the dock charted it, and never sailed back.",
            new[] { WeatherPhenomena.Storm, WeatherPhenomena.Rain, WeatherPhenomena.Umbra, WeatherPhenomena.Wind | WeatherPhenomena.StrongWind },
            DestinationUnlock.TideChart),
    };

    private const int UmbraPerMille = 350;

    public static bool HasUmbra(Destination destination)
    {
        Save save = Save.Inst;
        if (save == null) return false;
        int index = Array.IndexOf(All, destination);
        if (index < 0) return false;
        if (!save.IsUnlocked(destination)) return false;
        if (destination.Cost == 0) return false;
        if (index == save.destinationIndex) return false;
        if (index == OpenPaidIndex(save)) return false;
        return UmbraRoll(save.day, index) < UmbraPerMille;
    }

    private static int OpenPaidIndex(Save save)
    {
        if (save.destinationIndex < 0 || save.destinationIndex >= All.Length) return -1;
        if (All[save.destinationIndex].Cost > 0) return save.destinationIndex;
        for (int i = 0; i < All.Length; i++)
            if (All[i].Cost > 0 && save.IsUnlocked(All[i])) return i;
        return -1;
    }

    private static int UmbraRoll(int day, int index)
    {
        uint hash = 2166136261;
        hash ^= (uint)day;
        hash *= 16777619;
        hash ^= (uint)index;
        hash *= 16777619;
        return (int)((hash & 0xFFFF) % 1000);
    }
}

public static class DestinationUnlocks
{
    public static string HintFor(DestinationUnlock unlock) => unlock switch
    {
        DestinationUnlock.Radio => "Tune an old radio.",
        DestinationUnlock.Bookshelf => "Search a bookshelf.",
        DestinationUnlock.CrashedBell => "Find the crashed bell.",
        DestinationUnlock.Stargazer => "Ask a stargazer.",
        DestinationUnlock.TideChart => "Read the logbook on the dock.",
        _ => "Unknown.",
    };
}
