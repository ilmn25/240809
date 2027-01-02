using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Item 
{
    private static readonly Dictionary<ID, Item> Dictionary = new ();
    public ID ID; 
    public int StackSize;
    public ItemRarity Rarity; 
    
    public float Scale = 1; 
    public SfxID Sfx; 
    
    public ItemType Type; 
    public ItemGesture Gesture;
    
    public float Speed;
    public float Range;
    public ProjectileInfo ProjectileInfo;
    public int Durability = -1;
    public StatusEffect StatusEffect; 
    public float ProjectileOffset;
    public Vector2 HoldoutOffset;
    public float RotationOffset = 90;
    public int HungerValue; // hunger restored when eaten (0 = not food)
    public int HealValue; // health restored when consumed (0 = no direct heal)
    public int DamageValue; // damage dealt to the eater when consumed (0 = safe)
    public int MaxHpBonus; // permanent max-health increase when consumed (0 = none)
    public int MaxHungerBonus; // permanent max-hunger increase when consumed (0 = none)
    public float MaxStaminaBonus; // permanent max-stamina increase when consumed (0 = none)
    public float StaminaRegenBonus; // permanent stamina-regen increase when consumed (0 = none)
    public float MoveSpeedBonus; // permanent move-speed increase when consumed (0 = none)
    public DestinationUnlock Unlocks; // destination unlocked when this item is consumed
    public int GuardHearts; // guard hearts this armor grants while carried (0 = none)
    public float EvadeChance; // chance to dodge a hit while this armor is carried (0 = none)
    public int StaminaBonus; // extra max stamina this armor grants while carried
    public float SwingSpeedBonus; // fractional swing speed this armor grants while carried
    public float Warmth; // 0..1 cold protection while this armor is carried
    public int BackpackSlots; // storage slots this backpack grants while carried (0 = none)
    public bool HealOnPickup;
    public bool Glow; // lights up the held tool's Glow light (torch, ...)

    /// <summary>Trade value in credit, authored per item (0 = derive from the recipe,
    /// see Trade).</summary>
    public int Worth;

    /// <summary>What a burnable item turns into when burned. Null = not burnable
    /// (single source of truth: no separate Burnable flag).</summary>
    public ID BurnResult = ID.Null;

    /// <summary>Whether this structure places directly as furniture: no build phase,
    /// can't be broken, and a mallet picks it back up into the player's inventory.</summary>
    public bool Furniture;

    /// <summary>Whether this item can be picked up by the player. False for
    /// cosmetic debris (blood) that should just sit on the ground.</summary>
    public bool Pickupable = true;
    /// <summary>If &gt; 0, this item despawns after this many seconds on the ground.</summary>
    public float DespawnTime;
     
    public string Name => Helper.ToDisplayName(ID);
    public string Description;

    /// <summary>Rich-text color of this item's rarity, for tooltips.</summary>
    public string RarityColor => Rarity switch
    {
        ItemRarity.Rare => "#55AAFF",
        ItemRarity.Epic => "#C66CFF",
        ItemRarity.Legendary => "#FFAA33",
        _ => "#FFFFFF",
    };

    /// <summary>Short action shown in the HUD for the held item (e.g. "place", "eat").
    /// Empty when the item has no quick action.</summary>
    public string ActionLabel => Type switch
    {
        ItemType.Block or ItemType.Structure => "place",
        ItemType.Consumable => "consume",
        ItemType.Tool => "use",
        _ => "",
    };

    // Shared construction for every item type (sprite scale, hand offset,
    // rarity, description). Type-specific fields are set by each Add* method.
    private static Item Make(ID id, ItemType type, string description, int stackSize, ItemRarity rarity = ItemRarity.Common, float scale = 0.6f)
    {
        return new Item
        {
            ID = id,
            Type = type,
            Gesture = ItemGesture.Swing,
            StackSize = stackSize,
            Rarity = rarity,
            Scale = scale,
            HoldoutOffset = new Vector2(0.5f, 0),
            Description = description,
        };
    }

    // Registers the item and its optional craft recipe in one place.
    private static void Register(Item itemData, Dictionary<ID, int> materials = null, int craftStack = 1, int time = 0, string[] modifiers = null)
    {
        if (materials != null)
            ItemRecipe.AddRecipe(itemData.ID, materials, craftStack, time, modifiers);
        Dictionary[itemData.ID] = itemData;
    }

    private static void AddMaterialDefinition(
        ID id,
        string description = "",
        Dictionary<ID, int> materials = null,
        int craftStack = 1,
        int time = 0,
        int stackSize = 30,
        bool pickupable = true,
        float despawnTime = 0f,
        ID burnResult = ID.Null,
        int worth = 0)
    {
        Item itemData = Make(id, ItemType.Material, description, stackSize);
        itemData.Pickupable = pickupable;
        itemData.DespawnTime = despawnTime;
        itemData.BurnResult = burnResult;
        itemData.Worth = worth;
        Register(itemData, materials, craftStack, time);
    }

    private static void AddRelicDefinition(ID id, string description, ItemRarity rarity = ItemRarity.Rare, int worth = 0)
    {
        Item itemData = Make(id, ItemType.Material, description, 1, rarity);
        itemData.Worth = worth;
        Register(itemData);
    }
    private static void AddConsumableDefinition(
        ID id,
        int hungerValue,
        string description = "",
        Dictionary<ID, int> materials = null,
        int craftStack = 1,
        int time = 0,
        int stackSize = 30,
        int healValue = 0,
        int damageValue = 0,
        int maxHpBonus = 0,
        int maxHungerBonus = 0,
        float maxStaminaBonus = 0,
        float staminaRegenBonus = 0,
        float moveSpeedBonus = 0,
        int worth = 0,
        DestinationUnlock unlocks = DestinationUnlock.None)
    {
        Item itemData = Make(id, ItemType.Consumable, description, stackSize);
        itemData.HungerValue = hungerValue;
        itemData.HealValue = healValue;
        itemData.DamageValue = damageValue;
        itemData.MaxHpBonus = maxHpBonus;
        itemData.MaxHungerBonus = maxHungerBonus;
        itemData.MaxStaminaBonus = maxStaminaBonus;
        itemData.StaminaRegenBonus = staminaRegenBonus;
        itemData.MoveSpeedBonus = moveSpeedBonus;
        itemData.Worth = worth;
        itemData.Unlocks = unlocks;
        Register(itemData, materials, craftStack, time);
    }

    private static void AddBlockDefinition(
        ID id,
        int breakCost = 1,
        int breakThreshold = 1,
        SfxID sfx = SfxID.HitSand,
        string description = "",
        Dictionary<ID, int> materials = null,
        int craftStack = 1,
        int time = 0,
        int stackSize = 200,
        ID burnResult = ID.Null,
        int worth = 0)
    {
        Entity.AddBlock(id);
        Block.AddBlockDefinition(id, breakThreshold, breakCost);

        Item itemData = Make(id, ItemType.Block, description, stackSize);
        itemData.Sfx = sfx;
        itemData.Speed = 4;
        itemData.Range = 5;
        itemData.BurnResult = burnResult;
        itemData.Worth = worth;
        Register(itemData, materials, craftStack, time);
    }

    private static void AddToolDefinition(
        ID id,
        ItemGesture gesture,
        SfxID sfx = SfxID.Sword,
        int stackSize = 1,
        ItemRarity rarity = ItemRarity.Common,

        float speed = 1,
        float range = 1,
        ProjectileInfo projectileInfo = null,
        int durability = 400,
        StatusEffect statusEffect = null,
        Vector2 holdoutOffset = new Vector2(),
        int rotationOffset = 0,
        float projectileOffset = 0,

        string description = "",
        Dictionary<ID, int> materials = null,
        int craftStack = 1,
        int time = 0,
        string[] modifiers = null,
        bool glow = false,
        int worth = 0
    )
    {

        Item itemData = Make(id, ItemType.Tool, description, stackSize, rarity, scale: 1);
        itemData.Gesture = gesture;
        itemData.Sfx = sfx;
        itemData.Speed = speed;
        itemData.Range = range;
        itemData.ProjectileInfo = projectileInfo;
        itemData.Durability = durability;
        itemData.StatusEffect = statusEffect;
        itemData.ProjectileOffset = projectileOffset;
        itemData.HoldoutOffset = holdoutOffset;
        itemData.RotationOffset = rotationOffset;
        itemData.Glow = glow;
        itemData.Worth = worth;
        Register(itemData, materials, craftStack, time, modifiers);
    }

    private static void AddArmorDefinition(
        ID id,
        int guardHearts,
        float evadeChance,
        int durability,
        string description = "",
        Dictionary<ID, int> materials = null,
        int time = 0,
        ItemRarity rarity = ItemRarity.Common,
        int staminaBonus = 0,
        float swingSpeedBonus = 0f,
        float warmth = 0f)
    {
        Item itemData = Make(id, ItemType.Armor, description, 1, rarity, scale: 1);
        itemData.GuardHearts = guardHearts;
        itemData.EvadeChance = evadeChance;
        itemData.StaminaBonus = staminaBonus;
        itemData.SwingSpeedBonus = swingSpeedBonus;
        itemData.Warmth = warmth;
        itemData.Durability = durability;
        Register(itemData, materials, 1, time);
    }

    private static void AddBackpackDefinition(
        ID id,
        int slots,
        string description = "",
        Dictionary<ID, int> materials = null,
        int time = 0,
        ItemRarity rarity = ItemRarity.Common)
    {
        Item itemData = Make(id, ItemType.Accessory, description, 1, rarity, scale: 1);
        itemData.BackpackSlots = slots;
        Register(itemData, materials, 1, time);
    }

    private static void AddStructureDefinition(
        ID id,
        Dictionary<ID, int> materials,
        int time = 200,
        SfxID sfx = SfxID.HitSand,
        string description = "",
        bool furniture = false,
        ID burnResult = ID.Null,
        int worth = 0)
    {
        Item itemData = Make(id, ItemType.Structure, description, 1, scale: 1);
        itemData.Sfx = sfx;
        itemData.Furniture = furniture;
        itemData.Speed = 1;
        itemData.Range = 5;
        itemData.BurnResult = burnResult;
        itemData.Worth = worth;
        Register(itemData, materials, 1, time);
    }

    /// <summary>Authored HP and required tool tier per placeable structure, for tooltips.</summary>
    private static readonly Dictionary<ID, (float Health, int Threshold)> StructureStats = new();

    /// <summary>Collects every structure's HP and breaking requirement from the machine
    /// that spawns it, which is the only place those values are authored. Runs once at
    /// startup: machines build a fresh info each call and containers allocate a storage,
    /// so this is far too expensive to repeat while hovering slots.</summary>
    public static void InitializeStructureStats()
    {
        if (StructureStats.Count > 0) return;

        foreach (Item item in Dictionary.Values)
        {
            if (item.Type != ItemType.Structure) continue;
            if (!Entity.Dictionary.ContainsKey(item.ID)) continue;
            if (Entity.CreateInfo(item.ID, Vector3.zero) is not StructureInfo info) continue;
            StructureStats[item.ID] = (info.Health, info.threshold);
        }
    }

    public static bool TryGetStructureStats(ID id, out (float Health, int Threshold) stats) =>
        StructureStats.TryGetValue(id, out stats);

    public static Item GetItem(ID id)
    {
        if (Dictionary.ContainsKey(id))
        {
            return Dictionary[id];
        }
        return null;
    }

    public static IEnumerable<Item> All => Dictionary.Values;

}
