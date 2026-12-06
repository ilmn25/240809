using UnityEngine;

public enum UpgradeId { MaxHealth, MaxStamina, MoveSpeed, MaxHunger, StaminaRegen }

public static class Upgrades
{
    public const int MaxHealthBonus = 1;
    public const float MaxStaminaBonus = 10f;
    public const float MoveSpeedBonus = 0.03f;
    public const float MoveSpeedBonusCap = 0.15f;
    public const int MaxHungerBonus = 1;
    public const float StaminaRegenBonus = 1f;

    public static UpgradeId[] RollOffers(string uid, int count)
    {
        UpgradeId[] all = (UpgradeId[])System.Enum.GetValues(typeof(UpgradeId));
        int seed = 0;
        foreach (char c in uid) seed = seed * 31 + c;
        System.Random rng = new System.Random(seed);

        for (int i = all.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (all[i], all[j]) = (all[j], all[i]);
        }

        UpgradeId[] result = new UpgradeId[Mathf.Min(count, all.Length)];
        System.Array.Copy(all, result, result.Length);
        return result;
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
}
