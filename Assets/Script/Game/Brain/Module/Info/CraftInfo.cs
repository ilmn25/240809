using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

[System.Serializable]
public class CraftInfo : SpriteStructureInfo
{
    private const int QueuePreview = 2;
    private const float SlagDropChance = 0.35f;
private static readonly Storage PlayerPool = CreateNoRefreshPool(ID.CrudePickaxe, ID.CrudeHatchet, ID.Spear, ID.Desk, ID.ConstructionStation, ID.Torch, ID.Campfire, ID.WoodenShield, ID.Shelf);

    private static readonly HashSet<ID> Smelted =
        new HashSet<ID> { ID.Lead, ID.Steel, ID.Casing, ID.Glass };

    private static readonly ID[] MaterialWants =
    {
        ID.LeadChunks, ID.IronChunks, ID.Meteorite, ID.Wood, ID.Plank, ID.Sticks, ID.Wool,
        ID.Flint, ID.Gravel, ID.Sand, ID.Brick, ID.Slag, ID.Charcoal, ID.Steel, ID.Lead, ID.Sulphur, ID.Casing,
        ID.Gunpowder, ID.Geode, ID.Fossil,
    };

    private static readonly ID[] RelicWants =
    {
        ID.PetrifiedDelver, ID.ThousandMenWedge, ID.StarCompass, ID.UnheardBell, ID.SunSphere,
        ID.BlazeReap, ID.CradleOfBlood, ID.HornOfPlenty, ID.Everlung, ID.Windstep, ID.SecondWind,
    };

    // Craft stations are ordered by progression tier. Every pool here is drawn on a
    // two-row, 6-wide grid, so a shared (RandomCount == 0) pool must hold at most 12 items.
    private static readonly Dictionary<ID, PoolDef> PoolDefs = new Dictionary<ID, PoolDef>
    {
        // Tier 1 — hand tools and the first stations.
        { ID.Desk, new PoolDef(0, true, ID.Furnace, ID.Sawmill, ID.Hammer, ID.LeadPickaxe, ID.LeadHatchet, ID.Javelin, ID.Workbench, ID.FieldStation, ID.Anvil) },

        // Tier 2 — machines, bows and general building.
        { ID.Workbench, new PoolDef(0, true, ID.WoodenBracers, ID.Smelter, ID.Anvil, ID.MasonryWorkbench, ID.CarpenterWorkbench, ID.CrockPot, ID.Grill, ID.Bucket, ID.Backpack,  ID.WoodenBoots) },
        { ID.CarpenterWorkbench, new PoolDef(0, true, ID.Bed, ID.Chair, ID.Sign, ID.Scarecrow, ID.Loom, ID.FieldStation, ID.Lamp, ID.ShortBow, ID.Arrow, ID.Carriage) },
        { ID.MasonryWorkbench, new PoolDef(0, true, ID.Stonecutter, ID.OwlStatue, ID.SteelBracers, ID.SteelBoots, ID.SteelShield) },
        { ID.FieldStation, new PoolDef(0, true, ID.ImprovisedPlanter, ID.CornSeed, ID.PumpkinSeed, ID.Sprinkler) },

        // Processing stations.
        { ID.Campfire, new PoolDef(0, true, ID.Charcoal, ID.MeatSkewer, ID.VeggieSkewer, ID.MixedSkewer, ID.ChickenSkewer, ID.CookedDeathcap) },
        { ID.Grill, new PoolDef(0, true, ID.CookedMeat, ID.CookedChicken, ID.CookedEgg) },
        { ID.CrockPot, new PoolDef(0, true, ID.CookedDeathcap) },
        { ID.Furnace, new PoolDef(0, true, ID.Brick, ID.Lead, ID.Sulphur, ID.Gunpowder) },
        { ID.Smelter, new PoolDef(0, true, ID.Glass, ID.Steel, ID.Casing) },
        { ID.Sawmill, new PoolDef(0, true, ID.Stake, ID.Plank, ID.Chest, ID.Barrel, ID.WoodenCrate, ID.WoodSpikeTrap, ID.WoodenBracers, ID.ToolRack) },
        { ID.Stonecutter, new PoolDef(0, true, ID.Brick, ID.BrickBlock) },
        { ID.Loom, new PoolDef(0, true, ID.Fabric, ID.Bandages, ID.Beanie, ID.FurHat, ID.Backpack, ID.LargeBackpack) },
        { ID.Anvil, new PoolDef(0, true, ID.SteelSword, ID.SteelAxe, ID.SteelPickaxe, ID.CompoundBow, ID.Crossbow, ID.MetalSpikeTrap, ID.LightningRod) },

        { ID.Merchant, new PoolDef(5, false, MaterialWants, ID.LeadPickaxe, ID.LeadHatchet, ID.Sledgehammer, ID.Spear, ID.SteelSword, ID.SteelAxe, ID.DiamondAxe, ID.Bed, ID.Lamp) },
        { ID.Nomad, new PoolDef(4, false, RelicWants, ID.DiamondAxe, ID.Rapier, ID.SteelAxe, ID.Spear, ID.Dagger, ID.Bandages, ID.Sulphur, ID.Casing, ID.Paper) },

        { ID.Collector, new PoolDef(5, false, ID.Brick, ID.Slag, ID.Charcoal, ID.LeadChunks, ID.Gravel, ID.Sand, ID.Flint, ID.Shell, ID.Mud, ID.Ash, ID.BirdShit, ID.SpiderWeb, ID.Sticks, ID.Cytoplasm, ID.Wool, ID.Cotton) },
    };

    public readonly List<ID> Pending = new List<ID>();

    [NonSerialized] private int _counter;
    [NonSerialized] private Storage _pool;
    [NonSerialized] private int _builtDay = -1;

    [NonSerialized] public float PriceMultiplier = 1f;

    public void RefreshDaily()
    {
        int day = Save.Inst?.day ?? 0;
        if (_builtDay == day) return;

        _builtDay = day;
        _pool = null;
        PriceMultiplier = Random.Range(0.8f, 1.2f);
    }

    public int PriceOf(ID itemID) => Mathf.Max(1, Mathf.RoundToInt(Trade.Worth(itemID) * PriceMultiplier));

    public override void Initialize()
    {
        base.Initialize();
        operationType = OperationType.Chopping;
    }

    // Don't let the station be lifted away mid-craft, or the queued item is lost.
    protected override bool CanDismantleNow => Pending.Count == 0;
    protected override string DismantleBlockedMessage => "I should let it finish first.";

    public override void Update()
    {
        if (Pending.Count == 0)
            return;

        // Drop queued items that no longer have a recipe, so a stale queue can't stall.
        ItemRecipe recipe = ItemRecipe.GetRecipe(Pending[0]);
        if (recipe == null)
        {
            Pending.RemoveAt(0);
            return;
        }

        if (_counter == recipe.Time)
        {
            ItemSlot crafted = ItemRecipe.CreateCraftedSlot(Pending[0]);
            Vector3 output = Machine.transform.position + OutputOffset();
            FloatingText.ShowItem(output + Vector3.up, crafted, false);
            Entity.SpawnItem(crafted, output, stackOnSpawn: false);
            if (Smelted.Contains(Pending[0]) && Random.value < SlagDropChance)
                Entity.SpawnItem(ID.Slag, output, stackOnSpawn: false);
            Tutorial.OnCraft(Pending[0]);
            Pending.RemoveAt(0);
            _counter = 0;
            StructureMachine.InteractFeedback(this);

            // Keep clients' pending queue (and crafting-machine glow) in sync
            // when a craft finishes, not just when a recipe is queued.
            if (Helper.IsHost())
                StorageSync.SendCraftUpdate(uid, GetStoragePool(), Pending);
        }
        else
        {
            _counter++;
        }
    }

    public bool IsConverting()
    {
        return Pending.Count > 0;
    }

    protected override string Status => CraftingLabel() is { } crafting ? "Crafting: " + crafting : null;

    public override string WorldStatus => CraftingLabel();

    public override string HoverDetails => base.HoverDetails ?? "RMB: open crafting";

    public string CraftingLabel()
    {
        if (Pending.Count == 0) return null;

        ItemRecipe recipe = ItemRecipe.GetRecipe(Pending[0]);
        var text = new StringBuilder(Helper.ToDisplayName(Pending[0]));
        if (recipe is { Time: > 0 } && Helper.IsHost())
            text.Append(' ').Append(Mathf.RoundToInt(Mathf.Clamp01(_counter / (float)recipe.Time) * 100f)).Append('%');

        int shown = Mathf.Min(Pending.Count - 1, QueuePreview);
        for (int i = 1; i <= shown; i++)
            text.Append(i == 1 ? " -> " : ", ").Append(Helper.ToDisplayName(Pending[i]));

        int hidden = Pending.Count - 1 - shown;
        if (hidden > 0) text.Append(" +").Append(hidden);
        return text.ToString();
    }

    public static CraftInfo CreateStructureInfo(ID structureId, float health, SfxID sfxHit, SfxID sfxDestroy)
    {
        return new CraftInfo()
        {
            Health = health,
            Loot = structureId,
            SfxHit = sfxHit,
            SfxDestroy = sfxDestroy,
        };
    }

    /// <summary>Items this shop will buy from the player, paying their sell price.</summary>
    public bool WantsItem(ID itemID)
    {
        ID poolID = id != ID.Null ? id : Loot;
        if (!PoolDefs.TryGetValue(poolID, out PoolDef def) || def.Wants == null) return false;
        return System.Array.IndexOf(def.Wants, itemID) >= 0;
    }

    public Storage GetStoragePool()
    {
        ID poolID = id != ID.Null ? id : Loot;
        if (!PoolDefs.TryGetValue(poolID, out PoolDef def))
            return null;

        return def.Shared ? def.SharedStorage ??= Build(def)
                          : _pool ??= Build(def);
    }

    private static Storage Build(PoolDef def)
    {
        ID[] items = def.RandomCount > 0 ? PickRandom(def.Items, def.RandomCount) : def.Items;
        Storage storage = new NoRefreshStorage(items.Length);
        foreach (ID item in items)
            storage.CreateAndAddItem(item);

        return storage;
    }

    private static ID[] PickRandom(ID[] source, int count)
    {
        count = Mathf.Min(count, source.Length);
        ID[] copy = (ID[])source.Clone();
        for (int i = 0; i < count; i++)
        {
            int j = Random.Range(i, copy.Length);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }

        return copy[..count];
    }

    public static Storage GetPlayerPool()
    {
        return PlayerPool;
    }

    private static Storage CreateNoRefreshPool(params ID[] recipes)
    {
        Storage storage = new NoRefreshStorage(10);
        foreach (ID recipe in recipes)
            storage.CreateAndAddItem(recipe);

        return storage;
    }

    private class PoolDef
    {
        public readonly ID[] Items;
        public readonly int RandomCount;
        public readonly bool Shared;
        public readonly ID[] Wants;
        public Storage SharedStorage;

        public PoolDef(int randomCount, bool shared, ID[] wants, params ID[] items)
        {
            Items = items;
            RandomCount = randomCount;
            Shared = shared;
            Wants = wants;
        }

        public PoolDef(int randomCount, bool shared, params ID[] items)
            : this(randomCount, shared, null, items) { }
    }

}
