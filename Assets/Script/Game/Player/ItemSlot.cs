using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using UnityEngine;

[System.Serializable]
public class ItemSlot
{
    public int Stack = 0;
    public int Durability;
    public ID ID;
    public string Modifier;
    public bool Locked;

    [OnDeserialized]
    private void MigrateLegacyIds(StreamingContext context)
    {
        if (ID == ID.CopperChunksLegacy) ID = ID.LeadChunks;
        // Slots saved before wear travelled with a stack carry no durability, which would
        // break a wear-limited tool on its first use. Give them the item's authored wear.
        if (Stack > 0 && Durability <= 0 && Info is { Durability: > 0 })
            Durability = Info.Durability;
    }
    [NonSerialized] private Item _item;
    public Item Info
    {
        get
        {
            if (_item == null || _item.ID != ID)
                _item = Item.GetItem(ID);
            return _item;
        }
    }
    public ItemSlot(){}
    public ItemSlot(ID id, int count = 1)
    {
        ID = id;
        Stack = count;
        Durability = Item.GetItem(id).Durability;
    }
    
    /// <summary>Name plus the stack count for items that stack: "wood x 5".</summary>
    public string Title
    {
        get
        {
            string name = Modifier == null ? Info.Name : Modifier + " " + Info.Name;
            bool stacks = Info.Type is ItemType.Block or ItemType.Material or ItemType.Consumable;
            return stacks ? $"{name} x {Stack}" : name;
        }
    }

    /// <summary>Tooltip body: the item description, then one "number label" stat per line.</summary>
    public string Describe()
    {
        string stats = string.Join("\n", StatLines());
        string description = Info.Description?.TrimEnd() ?? "";

        if (stats.Length == 0) return description;
        return description.Length == 0 ? stats : description + "\n\n" + stats;
    }

    /// <summary>Full tooltip: the title, then <see cref="Describe"/> directly beneath it.
    /// The title is tinted by worth tier, Terraria-style.</summary>
    public string Tooltip()
    {
        string body = Describe();
        string color = Trade.IsCoin(ID) ? Trade.CoinColor(ID) : Trade.TierColor(ID);
        string title = Stack > 0 ? $"<color={color}>{Title}</color>" : Title;
        return body.Length == 0 ? title : title + "\n" + body;
    }

    /// <summary>Every stat this item type has, in a fixed order so the same information always
    /// lands in the same place: what it does, then what it costs to use.</summary>
    private IEnumerable<string> StatLines()
    {
        switch (Info.Type)
        {
            case ItemType.Block:
                foreach (string line in BlockStats())
                    yield return line;
                break;

            case ItemType.Structure:
                foreach (string line in StructureStats())
                    yield return line;
                break;

            case ItemType.Tool:
                foreach (string line in ToolStats())
                    yield return line;
                break;

            case ItemType.Armor:
                foreach (string line in ArmorStats())
                    yield return line;
                break;

            case ItemType.Accessory:
                foreach (string line in BackpackStats())
                    yield return line;
                break;

            case ItemType.Consumable:
                foreach (string line in ConsumableStats())
                    yield return line;
                break;
        }

        int worth = Trade.Worth(ID);
        if (worth > 0)
            yield return "worth " + Trade.Format(worth);
    }

    /// <summary>How much punishment a placed block takes, and how strong a tool must be
    /// to work it (see Block.BreakCost / Block.BreakThreshold).</summary>
    private IEnumerable<string> BlockStats()
    {
        Block block = Block.GetBlock(ID);
        if (block == null) yield break;

        yield return block.BreakCost + " durability";
        if (block.BreakThreshold > 0)
            yield return block.BreakThreshold + " breaking required";
    }

    /// <summary>Same two numbers for a placeable structure, taken from the machine's
    /// authored info (see Item.InitializeStructureStats).</summary>
    private IEnumerable<string> StructureStats()
    {
        if (!Item.TryGetStructureStats(ID, out (float Health, int Threshold) stats)) yield break;

        yield return stats.Health.ToString("0.#") + " durability";
        if (stats.Threshold > 0)
            yield return stats.Threshold + " breaking required";
    }

    private IEnumerable<string> ConsumableStats()
    {
        if (Info.HealValue > 0)
            yield return Info.HealValue + " health restored";
        if (Info.HungerValue > 0)
            yield return Info.HungerValue + " hunger restored";
        if (Info.MaxHpBonus > 0)
            yield return Info.MaxHpBonus + " max health permanently";
        if (Info.MaxHungerBonus > 0)
            yield return Info.MaxHungerBonus + " max hunger permanently";
        if (Info.MaxStaminaBonus > 0)
            yield return "+" + Info.MaxStaminaBonus.ToString("0") + " max stamina permanently";
        if (Info.StaminaRegenBonus > 0)
            yield return "+" + Info.StaminaRegenBonus.ToString("0") + " stamina regen permanently";
        if (Info.MoveSpeedBonus > 0)
            yield return "+" + Mathf.RoundToInt(Info.MoveSpeedBonus * 100f) + "% move speed permanently";
    }

    private IEnumerable<string> BackpackStats()
    {
        if (Info.BackpackSlots > 0)
            yield return Info.BackpackSlots + " storage slots";
    }

    private IEnumerable<string> ArmorStats()
    {
        if (Info.GuardHearts > 0)
            yield return Info.GuardHearts + " guard hearts";
        if (Info.StaminaBonus > 0)
            yield return "+" + Info.StaminaBonus + " max stamina";
        if (Info.SwingSpeedBonus > 0)
            yield return "+" + Mathf.RoundToInt(Info.SwingSpeedBonus * 100f) + "% swing speed";
        if (Info.EvadeChance > 0)
            yield return Mathf.RoundToInt(Info.EvadeChance * 100f) + "% evade";
        if (Info.Warmth > 0)
            yield return Mathf.RoundToInt(Info.Warmth * 100f) + "% warmth";
        yield return Durability + " hits";
    }

    private IEnumerable<string> ToolStats()
    {
        if (Durability != -1)
            yield return Durability + " durability";

        ProjectileInfo projectile = Info.ProjectileInfo;
        if (projectile == null) yield break;

        ItemAffix affix = ItemAffixes.Get(Modifier);
        float damageMultiplier = affix?.Damage ?? 1f;
        float knockbackMultiplier = affix?.Knockback ?? 1f;
        float speedMultiplier = affix?.Speed ?? 1f;
        float critBonus = affix?.Crit ?? 0f;

        yield return Mathf.RoundToInt(projectile.Damage * damageMultiplier) + " damage";
        yield return Mathf.RoundToInt(projectile.Knockback * knockbackMultiplier) + " knockback";
        yield return (Info.Speed * speedMultiplier).ToString("0.##") + " attack speed";
        if (projectile.CritChance + critBonus > 0)
            yield return (projectile.CritChance + critBonus).ToString("0.#") + "% crit";
        if (projectile.Spread > 0)
            yield return projectile.Spread.ToString("0.#") + " spread";
        if (projectile.Recoil > 0)
            yield return projectile.Recoil.ToString("0.#") + " recoil";

        if (projectile.HitEffect != null)
        {
            string effect = string.IsNullOrEmpty(projectile.HitEffect.Name)
                ? Helper.ToDisplayName(projectile.HitEffect.EffectID, lowercase: true)
                : projectile.HitEffect.Name.ToLower();
            yield return (projectile.HitEffectOnCrit ? "crits cause " : "causes ") + effect;
        }

        if (projectile.Breaking > 0)
        {
            string operation = projectile.OperationType switch
            {
                OperationType.Dismantling => "dismantling",
                OperationType.Mining => "mining",
                OperationType.Cutting => "breaking",
                OperationType.Chopping => "chopping",
                _ => "",
            };
            if (operation.Length > 0)
                yield return projectile.Breaking + " " + operation;
        }

        if (projectile.Ammo != ID.Null)
            yield return "ammo " + (AmmoRegistry.DescribeForGun(ID) ?? Helper.ToDisplayName(projectile.Ammo, lowercase: true));
    }

    /// <summary>Copy of these contents, leaving the source slot untouched.</summary>
    public ItemSlot Clone() => new ItemSlot
    {
        ID = ID,
        Stack = Stack,
        Durability = Durability,
        Modifier = Modifier,
        Locked = Locked,
    };

    public void clear()
    {
        Stack = 0;
        ID = ID.Null;
        Modifier = null;
        Locked = false;
    }
 
    public void Add(ItemSlot slot, int amountToAdd = 0)
    { 
        if (slot.isEmpty()) return; 
        int maxStackSize = slot.Info.StackSize;
        int addableAmount;

        if (amountToAdd == 0)
            addableAmount = Math.Min(slot.Stack, maxStackSize - Stack);
        else
            addableAmount = Math.Min(amountToAdd, Math.Min(slot.Stack, maxStackSize - Stack));

        if (isEmpty())
        {
            ID = slot.ID;
            Modifier = slot.Modifier;
            Locked = slot.Locked;
            // Wear travels with the item, so a tool that moves slots keeps what it has left.
            Durability = slot.Durability;
        }

        Stack += addableAmount;
        slot.Stack -= addableAmount;

        if (slot.Stack == 0) slot.clear();
    }

    public bool isSame(ItemSlot slot)
    {
        return slot.ID == ID && slot.Modifier == Modifier;
    }
    public bool isSame(ID stringID, string modifier)
    {
        return stringID == ID && modifier == Modifier;
    }
    
    public bool isEmpty()
    {
        return Stack == 0;
    }
    public bool isFull()
    {
        return Stack == Info.StackSize;
    }
     
}