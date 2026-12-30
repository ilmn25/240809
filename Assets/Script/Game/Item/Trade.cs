using System.Collections.Generic;
using UnityEngine;

/// <summary>Terraria-style value tiers. An item's tier comes from what it is worth, so
/// expensive loot reads as rare without a hand-authored label on every item.</summary>
public enum WorthTier { Common, Uncommon, Rare, Epic, Legendary }

/// <summary>Item worth and the credit economy. Worth is a property of the item
/// (Item.Worth) and falls back to a raw-material value or the craft recipe.</summary>
public static class Trade
{
    public const string ShortageColor = "#FF5555";
    public const string FulfilledColor = "#8FE38F";

    public static string Colored(string text, bool affordable) =>
        $"<color={(affordable ? FulfilledColor : ShortageColor)}>{text}</color>";

    private static readonly int[] TierMinimums =
    {
        0,
        5,
        10,
        100,
        150,
    };

    private static readonly Dictionary<ID, int> FixedWorth = new Dictionary<ID, int>
    {
        { ID.StoneBlock, 1 }, { ID.GrassBlock, 1 }, { ID.WoodBlock, 2 }, { ID.ForestBlock, 2 },
        { ID.Wood, 2 }, { ID.MourningWood, 4 }, { ID.Sticks, 1 }, { ID.Sand, 1 }, { ID.Gravel, 1 },
        { ID.Mud, 1 }, { ID.Flint, 2 }, { ID.Ash, 1 }, { ID.Shell, 1 }, { ID.Wool, 3 },
        { ID.IronChunks, 4 }, { ID.LeadChunks, 5 }, { ID.Meteorite, 6 }, { ID.Acorn, 1 },
        { ID.Cytoplasm, 2 }, { ID.SpiderWeb, 1 }, { ID.Silk, 2 }, { ID.BirdShit, 1 }, { ID.Geode, 5 },
        { ID.Fossil, 8 }, { ID.Orchids, 1 }, { ID.Tulips, 1 }, { ID.Daisies, 1 },
        { ID.Deathcap, 2 }, { ID.OysterShrooms, 2 }, { ID.Toadstool, 2 }, { ID.Berries, 1 },
        { ID.Cotton, 2 },
        { ID.Meat, 2 }, { ID.Egg, 2 }, { ID.Corn, 2 }, { ID.Pumpkin, 2 },

        { ID.PetrifiedDelver, 150 }, { ID.ThousandMenWedge, 120 },
        { ID.StarCompass, 180 }, { ID.UnheardBell, 180 },
        { ID.SunSphere, 150 }, { ID.BlazeReap, 200 },
        { ID.CradleOfBlood, 150 }, { ID.HornOfPlenty, 150 },
        { ID.Everlung, 150 }, { ID.Windstep, 150 }, { ID.SecondWind, 150 },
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

    /// <summary>Worth tier for a credit value.</summary>
    public static WorthTier TierOf(int credits)
    {
        for (int i = TierMinimums.Length - 1; i > 0; i--)
            if (credits >= TierMinimums[i]) return (WorthTier)i;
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

    /// <summary>Total credit value of everything the given storage holds.</summary>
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

    public static void Give(int credits) => DiveMeta.Inst.AddCredit(credits);

    public static bool TryPay(int credits) => TryPay(ID.Null, 0, credits);

    public static bool CanAfford(ID item, int amount, int credits)
    {
        if (item == ID.Null && credits <= 0) return true;

        if (credits > 0 && DiveMeta.Inst.Credit < credits) return false;
        if (item != ID.Null && ItemRecipe.AmountIn(ItemRecipe.Sources(), item) < amount) return false;
        return true;
    }

    public static bool TryPay(ID item, int amount, int credits)
    {
        if (!CanAfford(item, amount, credits)) return false;

        if (credits > 0) Spend(credits);
        if (item != ID.Null) ItemRecipe.RemoveFrom(ItemRecipe.Sources(), item, amount);
        return true;
    }

    private static void Spend(int credits)
    {
        DiveMeta.Inst.TryPay(credits);
        if (Main.PlayerInfo != null)
            FloatingText.ShowSpentText(Main.PlayerInfo.position + Vector3.up, "-" + PlainFormat(credits));
    }

    public static string Format(int credits) => credits + " credit";

    public static string PlainFormat(int credits) => Format(credits);

    public static string Format(ID item, int amount, int credits, string empty)
    {
        if (credits > 0 && item != ID.Null)
            return $"{Format(credits)} and {amount} {Helper.ToDisplayName(item)}";
        if (credits > 0) return Format(credits);
        if (item != ID.Null) return $"{amount} {Helper.ToDisplayName(item)}";
        return empty;
    }
}
