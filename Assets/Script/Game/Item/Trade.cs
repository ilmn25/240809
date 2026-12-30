using System.Collections.Generic;
using UnityEngine;

/// <summary>Terraria-style value tiers. An item's tier comes from what it is worth, so
/// expensive loot reads as rare without a hand-authored label on every item.</summary>
public enum WorthTier { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>Item worth and the copper/silver/gold coin economy. Worth is a property of
/// the item (Item.Worth) and falls back to a raw-material value or the craft recipe.</summary>
public static class Trade
{
    public const int CopperPerSilver = Item.CoinsPerTier;
    public const int SilverPerGold = Item.CoinsPerTier;
    public const int CopperPerGold = CopperPerSilver * SilverPerGold;
    public const string ShortageColor = "#FF5555";
    public const string FulfilledColor = "#8FE38F";

    public static string Colored(string text, bool affordable) =>
        $"<color={(affordable ? FulfilledColor : ShortageColor)}>{text}</color>";

    /// <summary>Lowest copper value in each tier, in <see cref="WorthTier"/> order.</summary>
    private static readonly int[] TierMinimums =
    {
        0,                      // Common: under a silver
        CopperPerSilver,        // Uncommon: 1 silver
        5 * CopperPerSilver,    // Rare: 5 silver
        CopperPerGold,          // Epic: 1 gold
        5 * CopperPerGold,      // Legendary: 5 gold
    };

    private static readonly ID[] Tiers = { ID.Gold, ID.Silver, ID.Copper };

    private static readonly Dictionary<ID, string> CoinColors = new Dictionary<ID, string>
    {
        { ID.Gold, "#FFD24A" },
        { ID.Silver, "#C8CCD6" },
        { ID.Copper, "#D9784A" },
    };

    /// <summary>Rich-text color of a coin, matching its metal.</summary>
    public static string CoinColor(ID id) => CoinColors.TryGetValue(id, out string color) ? color : "#FFFFFF";

    /// <summary>Value of things that aren't crafted from other items: gathered materials,
    /// relics and treasure. Seeds the derived worth of everything made from them.</summary>
    private static readonly Dictionary<ID, int> FixedWorth = new Dictionary<ID, int>
    {
        { ID.StoneBlock, 2 }, { ID.GrassBlock, 2 }, { ID.WoodBlock, 4 }, { ID.ForestBlock, 4 },
        { ID.Wood, 4 }, { ID.MourningWood, 6 }, { ID.Sticks, 2 }, { ID.Sand, 2 }, { ID.Gravel, 2 },
        { ID.Mud, 2 }, { ID.Flint, 3 }, { ID.Ash, 2 }, { ID.Shell, 3 }, { ID.Wool, 5 },
        { ID.IronChunks, 6 }, { ID.LeadChunks, 5 }, { ID.Meteorite, 8 }, { ID.Acorn, 2 },
        { ID.Cytoplasm, 4 }, { ID.SpiderWeb, 2 }, { ID.Silk, 3 }, { ID.BirdShit, 2 }, { ID.Geode, 15 },
        { ID.Fossil, 20 }, { ID.Orchids, 2 }, { ID.Tulips, 2 }, { ID.Daisies, 2 },
        { ID.Deathcap, 4 }, { ID.OysterShrooms, 4 }, { ID.Toadstool, 4 }, { ID.Berries, 2 },
        { ID.Cotton, 3 },
        { ID.Meat, 3 }, { ID.Egg, 3 }, { ID.Corn, 3 }, { ID.Pumpkin, 3 },

        { ID.PetrifiedDelver, 3 * CopperPerGold }, { ID.ThousandMenWedge, 5 * CopperPerGold },
        { ID.StarCompass, 8 * CopperPerGold }, { ID.UnheardBell, 8 * CopperPerGold },
        { ID.SunSphere, 10 * CopperPerGold }, { ID.BlazeReap, 15 * CopperPerGold },
        { ID.CradleOfBlood, 5 * CopperPerGold }, { ID.HornOfPlenty, 5 * CopperPerGold },
        { ID.Everlung, 5 * CopperPerGold }, { ID.Windstep, 5 * CopperPerGold }, { ID.SecondWind, 5 * CopperPerGold },
    };

    private static readonly Dictionary<ID, int> WorthCache = new Dictionary<ID, int>();

    public static int Worth(ID id)
    {
        if (WorthCache.TryGetValue(id, out int cached)) return cached;

        Item item = Item.GetItem(id);
        int worth = item?.Worth ?? 0;
        if (worth <= 0 && FixedWorth.TryGetValue(id, out int fixedValue)) worth = fixedValue;
        if (worth <= 0) worth = Derived(item);

        WorthCache[id] = worth;
        return worth;
    }

    public static int SellPrice(ID id) => Mathf.Max(1, Worth(id) / 2);

    /// <summary>Worth tier for a copper value.</summary>
    public static WorthTier TierOf(int copper)
    {
        for (int i = TierMinimums.Length - 1; i > 0; i--)
            if (copper >= TierMinimums[i]) return (WorthTier)i;
        return WorthTier.Common;
    }

    public static WorthTier Tier(ID id) => TierOf(Worth(id));

    /// <summary>Tooltip color for a tier, in the order Terraria colors its rarities.</summary>
    public static string TierColor(WorthTier tier) => tier switch
    {
        WorthTier.Uncommon => "#9696FF",
        WorthTier.Rare => "#96FF96",
        WorthTier.Epic => "#FFB060",
        WorthTier.Legendary => "#FF8080",
        _ => "#FFFFFF",
    };

    public static string TierColor(ID id) => TierColor(Tier(id));

    public static bool IsCoin(ID id) => System.Array.IndexOf(Tiers, id) >= 0;

    /// <summary>The coins that make up the given copper amount, as item stacks.</summary>
    public static Dictionary<ID, int> Coins(int copper)
    {
        Dictionary<ID, int> coins = new Dictionary<ID, int>();
        foreach (KeyValuePair<ID, int> coin in Split(copper))
            coins[coin.Key] = coin.Value;
        return coins;
    }

    private static int Derived(Item item)
    {
        ItemRecipe recipe = item == null ? null : ItemRecipe.GetRecipe(item.ID);
        if (recipe == null) return 1;

        WorthCache[item.ID] = 0; // breaks recipe cycles

        int total = 0;
        foreach (KeyValuePair<ID, int> ingredient in recipe.Ingredients)
            total += Worth(ingredient.Key) * ingredient.Value;

        return Mathf.Max(1, total / Mathf.Max(1, recipe.Stack));
    }

    /// <summary>Total copper carried in the given storage.</summary>
    public static int Count(Storage storage)
    {
        if (storage?.List == null) return 0;

        return storage.Count(ID.Gold) * CopperPerGold
             + storage.Count(ID.Silver) * CopperPerSilver
             + storage.Count(ID.Copper);
    }

    public static int Count(IReadOnlyList<Storage> sources)
    {
        int total = 0;
        foreach (Storage storage in sources)
            total += Count(storage);
        return total;
    }

    /// <summary>Total copper value of everything the given storage holds.</summary>
    public static int Worth(Storage storage)
    {
        if (storage?.List == null) return 0;

        int total = 0;
        foreach (ItemSlot slot in storage.List)
        {
            if (slot == null || slot.ID == ID.Null || slot.Stack <= 0) continue;
            total += Worth(slot.ID) * slot.Stack;
        }
        return total;
    }

    public static bool TryPay(int coins) => TryPay(ID.Null, 0, coins);

    public static bool CanAfford(ID item, int amount, int coins)
    {
        if (item == ID.Null && coins <= 0) return true;

        List<Storage> sources = ItemRecipe.Sources();
        if (coins > 0 && Count(sources) < coins) return false;
        if (item != ID.Null && ItemRecipe.AmountIn(sources, item) < amount) return false;
        return true;
    }

    public static bool TryPay(ID item, int amount, int coins)
    {
        if (!CanAfford(item, amount, coins)) return false;

        List<Storage> sources = ItemRecipe.Sources();
        if (coins > 0) TrySpend(sources, coins);
        if (item != ID.Null) ItemRecipe.RemoveFrom(sources, item, amount);
        return true;
    }

    public static bool TrySpend(IReadOnlyList<Storage> sources, int price)
    {
        if (price <= 0) return true;

        int held = Count(sources);
        if (held < price) return false;

        Dictionary<PlayerInfo, int> holders = CoinHolders(sources);
        foreach (Storage storage in sources)
            foreach (ID coin in Tiers)
                storage.RemoveItem(coin, storage.Count(coin));

        Pay(sources[0], held - price);
        ReportCoinsSpent(holders);
        return true;
    }

    private static Dictionary<PlayerInfo, int> CoinHolders(IReadOnlyList<Storage> sources)
    {
        Dictionary<PlayerInfo, int> holders = null;
        foreach (Storage storage in sources)
        {
            if (storage.info is not PlayerInfo { Destroyed: false } player) continue;
            holders ??= new Dictionary<PlayerInfo, int>();
            holders[player] = (holders.TryGetValue(player, out int total) ? total : 0) + Count(storage);
        }
        return holders;
    }

    private static void ReportCoinsSpent(Dictionary<PlayerInfo, int> holders)
    {
        if (holders == null) return;
        foreach (KeyValuePair<PlayerInfo, int> pair in holders)
        {
            PlayerInfo player = pair.Key;
            int spent = pair.Value - Count(player.Storage) - Count(player.Backpack);
            if (spent > 0)
                FloatingText.ShowSpentText(player.position + Vector3.up, "-" + PlainFormat(spent));
        }
    }

    public static string PlainFormat(int copper)
    {
        List<string> parts = new List<string>();
        foreach (KeyValuePair<ID, int> coin in Split(copper))
            parts.Add(coin.Value + " " + Helper.ToDisplayName(coin.Key, lowercase: true));
        return string.Join(" ", parts);
    }

    public static void Pay(Storage storage, int copper)
    {
        if (storage?.List == null) return;

        foreach (KeyValuePair<ID, int> coin in Split(copper))
            storage.CreateAndAddItem(coin.Key, coin.Value);
    }

    public static void SpawnCoins(Vector3 position, int copper)
    {
        foreach (KeyValuePair<ID, int> coin in Split(copper))
            Entity.SpawnItem(coin.Key, position, coin.Value, stackOnSpawn: false);
    }

    /// <summary>Splits a copper amount into coin stacks, largest tier first.</summary>
    public static IEnumerable<KeyValuePair<ID, int>> Split(int copper)
    {
        int gold = copper / CopperPerGold;
        copper %= CopperPerGold;
        int silver = copper / CopperPerSilver;
        copper %= CopperPerSilver;

        if (gold > 0) yield return new KeyValuePair<ID, int>(ID.Gold, gold);
        if (silver > 0) yield return new KeyValuePair<ID, int>(ID.Silver, silver);
        if (copper > 0) yield return new KeyValuePair<ID, int>(ID.Copper, copper);
    }

    public static string Format(ID item, int amount, int coins, string empty)
    {
        if (coins > 0 && item != ID.Null)
            return $"{Format(coins)} and {amount} {Helper.ToDisplayName(item)}";
        if (coins > 0) return Format(coins);
        if (item != ID.Null) return $"{amount} {Helper.ToDisplayName(item)}";
        return empty;
    }

    public static string Format(int copper)
    {
        int gold = copper / CopperPerGold;
        copper %= CopperPerGold;
        int silver = copper / CopperPerSilver;
        copper %= CopperPerSilver;

        List<string> parts = new List<string>();
        if (gold > 0) parts.Add(CoinText(gold, ID.Gold));
        if (silver > 0) parts.Add(CoinText(silver, ID.Silver));
        if (copper > 0 || parts.Count == 0) parts.Add(CoinText(copper, ID.Copper));
        return string.Join(" ", parts);
    }

    private static string CoinText(int amount, ID coin) =>
        $"<color={CoinColor(coin)}>{amount} {Helper.ToDisplayName(coin, lowercase: true)}</color>";
}
