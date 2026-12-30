using UnityEngine;

public enum UpgradeId { MaxHealth, MaxStamina, MoveSpeed, MaxHunger, StaminaRegen }

public static class Upgrades
{
    public const int MaxHealthBonus = 2;
    public const float MaxStaminaBonus = 10f;
    public const float MoveSpeedBonus = 0.03f;
    public const float MoveSpeedBonusCap = 0.15f;
    public const int MaxHungerBonus = 1;
    public const float StaminaRegenBonus = 1f;

    public static readonly UpgradeId[] All = (UpgradeId[])System.Enum.GetValues(typeof(UpgradeId));

    public static UpgradeId RandomUpgrade() => All[Random.Range(0, All.Length)];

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
