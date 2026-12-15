using System.Collections.Generic;
using UnityEngine;

public enum UpgradeId { MaxHealth, MaxStamina, MoveSpeed, MaxHunger, StaminaRegen }

public static class Upgrades
{
    public const int BasePrice = 80;
    public const int MaxHealthBonus = 1;
    public const float MaxStaminaBonus = 10f;
    public const float MoveSpeedBonus = 0.03f;
    public const float MoveSpeedBonusCap = 0.15f;
    public const int MaxHungerBonus = 1;
    public const float StaminaRegenBonus = 1f;

    public static readonly UpgradeId[] All = (UpgradeId[])System.Enum.GetValues(typeof(UpgradeId));

    private static int MaxSpeedLevel => Mathf.RoundToInt(MoveSpeedBonusCap / MoveSpeedBonus);

    public static int Level(PlayerInfo player, UpgradeId id)
    {
        int stored = Levels(player)[(int)id];
        if (id != UpgradeId.MoveSpeed) return stored;

        int fromBonus = Mathf.RoundToInt(player.UpgradeSpeedBonus / MoveSpeedBonus);
        return Mathf.Min(MaxSpeedLevel, Mathf.Max(stored, fromBonus));
    }

    public static int MaxLevel(UpgradeId id) => id == UpgradeId.MoveSpeed ? MaxSpeedLevel : int.MaxValue;

    public static bool IsMaxed(PlayerInfo player, UpgradeId id) => Level(player, id) >= MaxLevel(id);

    public static int Price(PlayerInfo player, UpgradeId id) => BasePrice * (Level(player, id) + 1);

    public static UpgradeId[] RollOffers(string uid, int count, PlayerInfo player)
    {
        List<UpgradeId> pool = new List<UpgradeId>();
        foreach (UpgradeId id in All)
            if (!IsMaxed(player, id)) pool.Add(id);

        int seed = Save.Inst?.day ?? 0;
        foreach (char c in uid) seed = seed * 31 + c;
        System.Random rng = new System.Random(seed);

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        UpgradeId[] result = new UpgradeId[Mathf.Min(count, pool.Count)];
        pool.CopyTo(0, result, 0, result.Length);
        return result;
    }

    public static string OfferLabel(PlayerInfo player, UpgradeId id)
    {
        if (IsMaxed(player, id)) return $"<color=#888888>{Label(id)} (max)</color>";
        int price = Price(player, id);
        return Trade.Colored($"{Label(id)} Lv{Level(player, id) + 1} · {ShortPrice(price)}", Trade.CanAfford(ID.Null, 0, price));
    }

    private static string ShortPrice(int copper)
    {
        int gold = copper / Trade.CopperPerGold;
        copper %= Trade.CopperPerGold;
        int silver = copper / Trade.CopperPerSilver;
        copper %= Trade.CopperPerSilver;

        string text = "";
        if (gold > 0) text += $"{gold}g ";
        if (silver > 0) text += $"{silver}s ";
        if (copper > 0 || text.Length == 0) text += $"{copper}c";
        return text.TrimEnd();
    }

    public static string Label(UpgradeId id) => id switch
    {
        UpgradeId.MaxHealth => $"+{MaxHealthBonus} max health",
        UpgradeId.MaxStamina => $"+{MaxStaminaBonus:0} max stamina",
        UpgradeId.MoveSpeed => $"+{MoveSpeedBonus * 100f:0}% move speed",
        UpgradeId.MaxHunger => $"+{MaxHungerBonus} max hunger",
        UpgradeId.StaminaRegen => $"+{StaminaRegenBonus:0} stamina regen",
        _ => "",
    };

    public static string FoundText(UpgradeId id) => id switch
    {
        UpgradeId.MaxHealth => "Your wounds knit together.",
        UpgradeId.MaxStamina => "You feel tireless.",
        UpgradeId.MoveSpeed => "Your legs feel lighter.",
        UpgradeId.MaxHunger => "Your stomach feels bottomless.",
        UpgradeId.StaminaRegen => "You catch your breath faster.",
        _ => "",
    };

    public static void Apply(PlayerInfo player, UpgradeId id)
    {
        Levels(player)[(int)id]++;
        switch (id)
        {
            case UpgradeId.MaxHealth:
                player.BaseHealthMax += MaxHealthBonus;
                player.HealthMax += MaxHealthBonus;
                player.ApplyHeal(MaxHealthBonus);
                break;
            case UpgradeId.MaxStamina:
                player.StaminaMaxBonus += MaxStaminaBonus;
                player.Stamina = Mathf.Min(player.StaminaCap, player.Stamina + MaxStaminaBonus);
                break;
            case UpgradeId.MoveSpeed:
                player.UpgradeSpeedBonus = Mathf.Min(MoveSpeedBonusCap, player.UpgradeSpeedBonus + MoveSpeedBonus);
                break;
            case UpgradeId.MaxHunger:
                player.HungerMax += MaxHungerBonus;
                player.Hunger += MaxHungerBonus;
                break;
            case UpgradeId.StaminaRegen:
                player.StaminaRegenBonus += StaminaRegenBonus;
                break;
        }
    }

    private static int[] Levels(PlayerInfo player)
    {
        player.UpgradeLevels ??= new int[All.Length];
        return player.UpgradeLevels;
    }
}
