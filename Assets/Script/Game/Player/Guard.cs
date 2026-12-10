using UnityEngine;

public static class Guard
{
    public const float RechargeInterval = 0.35f;
    public const float RechargeDelay = 3f;
    public const float MaxEvade = 0.5f;

    public static int Max(Storage storage)
    {
        if (storage?.List == null) return 0;
        int total = 0;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot)) total += slot.Info.GuardHearts;
        return total;
    }

    public static float Evade(Storage storage)
    {
        if (storage?.List == null) return 0f;
        float total = 0f;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot)) total += slot.Info.EvadeChance;
        return Mathf.Min(MaxEvade, total);
    }

    public static void Refresh(PlayerInfo player)
    {
        player.GuardMax = Max(player.Storage);
        if (player.GuardCurrent > player.GuardMax) player.GuardCurrent = player.GuardMax;
    }

    public static int Absorb(PlayerInfo player, int damage)
    {
        if (damage <= 0 || player.GuardCurrent <= 0) return damage;
        ItemSlot armor = Wearable(player.Storage);
        if (armor == null) return damage;

        player.GuardCurrent--;
        player.GuardRechargeAt = Time.time + RechargeDelay;
        armor.Durability--;
        if (armor.Durability <= 0) armor.clear();
        player.Storage.NotifyChanged();
        Refresh(player);
        return 0;
    }

    private static bool IsArmor(ItemSlot slot) =>
        slot is { Stack: > 0 } && slot.Info?.Type == ItemType.Armor && slot.Durability > 0;

    public static int Stamina(Storage storage)
    {
        if (storage?.List == null) return 0;
        int total = 0;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot)) total += slot.Info.StaminaBonus;
        return total;
    }

    public static float SwingSpeed(Storage storage)
    {
        if (storage?.List == null) return 0f;
        float total = 0f;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot)) total += slot.Info.SwingSpeedBonus;
        return total;
    }

    public static float Warmth(Storage storage)
    {
        if (storage?.List == null) return 0f;
        float total = 0f;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot)) total += slot.Info.Warmth;
        return Mathf.Min(1f, total);
    }

    /// <summary>Slots granted by the best backpack carried. Backpacks don't stack; the
    /// largest one wins.</summary>
    public static int BackpackSlots(Storage storage)
    {
        if (storage?.List == null) return 0;
        int slots = 0;
        foreach (ItemSlot slot in storage.List)
        {
            if (slot is not { Stack: > 0 } || slot.Info?.Type != ItemType.Accessory) continue;
            slots = Mathf.Max(slots, slot.Info.BackpackSlots);
        }
        return slots;
    }

    private static ItemSlot Wearable(Storage storage)
    {
        if (storage?.List == null) return null;
        foreach (ItemSlot slot in storage.List)
            if (IsArmor(slot) && slot.Info.GuardHearts > 0) return slot;
        return null;
    }
}
