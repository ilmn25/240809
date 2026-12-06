using System.Collections.Generic;

/// <summary>
/// Data-driven definition for a harvestable plant/decor. Each harvestable ID
/// maps to one of these in HarvestableRegistry. Adding a new harvestable is
/// just registering one entry — no per-entity logic needed.
/// </summary>
public class HarvestableDefinition
{
    /// <summary>Drop table rolled on every harvest. Null/empty = drops nothing.</summary>
    public Loot Drops;
    /// <summary>If true, the harvestable is destroyed after being harvested.
    /// If false, it stays so it can be harvested repeatedly.</summary>
    public bool DestroyOnHarvest = true;
    /// <summary>Seconds before a non-destroyed harvestable regrows and can be
    /// harvested again (0 = always harvestable). Prevents infinite farming.</summary>
    public float RegrowTime = 0f;
    public OperationType RequiredTool = OperationType.None;

    public HarvestableDefinition(bool destroyOnHarvest = true, float regrowTime = 0f, OperationType requiredTool = OperationType.None)
    {
        DestroyOnHarvest = destroyOnHarvest;
        RegrowTime = regrowTime;
        RequiredTool = requiredTool;
    }

    /// <summary>Convenience: create a definition with a drop table.</summary>
    public HarvestableDefinition(Loot drops, bool destroyOnHarvest = true, float regrowTime = 0f, OperationType requiredTool = OperationType.None)
    {
        Drops = drops;
        DestroyOnHarvest = destroyOnHarvest;
        RegrowTime = regrowTime;
        RequiredTool = requiredTool;
    }

    public bool CanHarvestWith(ProjectileInfo tool) =>
        RequiredTool == OperationType.None ||
        tool != null && tool.OperationType == RequiredTool;
}

/// <summary>
/// Central, data-driven registry of all harvestable entities. Each harvestable
/// ID maps to a HarvestableDefinition describing its drops and behavior.
/// Adding a new harvestable is just one entry here.
/// </summary>
public static class HarvestableRegistry
{
    private static readonly Dictionary<ID, HarvestableDefinition> Map = new Dictionary<ID, HarvestableDefinition>();

    /// <summary>Register all harvestable definitions. Called once at startup.</summary>
    public static void Initialize()
    {
        Loot bush = new Loot(ID.Bush);
        bush.Add(1f, 2, ID.Sticks);
        bush.Add(1f, 1, ID.Berries);
        bush.Add(0.5f, 1, ID.Berries);
        Register(ID.Bush, new HarvestableDefinition(bush, destroyOnHarvest: false, regrowTime: 20f));

        Loot grass = new Loot(ID.Grass);
        grass.Add(0.10f, 1, ID.Sticks, ID.Flint);
        grass.Add(0.01f, 1, ID.CornSeed, ID.PumpkinSeed);
        Register(ID.Grass, new HarvestableDefinition(grass));

        Loot deathcap = new Loot(ID.Deathcap);
        deathcap.Add(1f, 1, ID.Deathcap);
        Register(ID.Deathcap, new HarvestableDefinition(deathcap));

        Loot orchids = new Loot(ID.Orchids);
        orchids.Add(1f, 1, ID.Orchids);
        Register(ID.Orchids, new HarvestableDefinition(orchids));

        Loot tulips = new Loot(ID.Tulips);
        tulips.Add(1f, 1, ID.Tulips);
        Register(ID.Tulips, new HarvestableDefinition(tulips));

        Loot daisies = new Loot(ID.Daisies);
        daisies.Add(1f, 1, ID.Daisies);
        Register(ID.Daisies, new HarvestableDefinition(daisies));

        Loot oysterShrooms = new Loot(ID.OysterShrooms);
        oysterShrooms.Add(1f, 1, ID.OysterShrooms);
        Register(ID.OysterShrooms, new HarvestableDefinition(oysterShrooms));

        Loot toadstool = new Loot(ID.Toadstool);
        toadstool.Add(1f, 1, ID.Toadstool);
        Register(ID.Toadstool, new HarvestableDefinition(toadstool));

        Loot cotton = new Loot(ID.Cotton);
        cotton.Add(1f, 1, ID.Cotton);
        cotton.Add(0.5f, 1, ID.Cotton);
        Register(ID.Cotton, new HarvestableDefinition(cotton));

        Loot table = new Loot(ID.Table);
        table.Add(1f, 2, ID.Plank);
        table.Add(0.5f, 2, ID.Sticks);
        Register(ID.Table, new HarvestableDefinition(table));

        Loot web = new Loot(ID.SpiderWeb);
        web.Add(1f, 1, ID.SpiderWeb);
        Register(ID.SpiderWeb, new HarvestableDefinition(web));

        Loot skeleton = new Loot(ID.Skeleton);
        skeleton.Add(0.4f, 1, ID.Flint);
        skeleton.Add(0.35f, 1, ID.Femur);
        Register(ID.Skeleton, new HarvestableDefinition(skeleton));

        Loot pot = new Loot(ID.OldPot);
        pot.Add(0.7f, 1, ID.Silver, ID.Copper);
        pot.Add(0.4f, 1, ID.Steel, ID.Slag);
        pot.Add(0.3f, 1, ID.Foul, ID.Bandages);
        Register(ID.OldPot, new HarvestableDefinition(pot));

        Loot fallenTree = new Loot(ID.FallenTree);
        fallenTree.Add(1f, 1, ID.Log);
        fallenTree.Add(0.5f, 1, ID.Log);
        fallenTree.Add(0.7f, 2, ID.Sticks);
        fallenTree.Add(0.25f, 1, ID.Acorn);
        Register(ID.FallenTree, new HarvestableDefinition(fallenTree, requiredTool: OperationType.Chopping));

        Loot mudPile = new Loot(ID.MudPile);
        mudPile.Add(1f, 3, ID.Mud);
        mudPile.Add(0.5f, 2, ID.Sticks);
        mudPile.Add(0.2f, 1, ID.Flint);
        mudPile.Add(0.2f, 1, ID.Gravel);
        Register(ID.MudPile, new HarvestableDefinition(mudPile, requiredTool: OperationType.Mining));

        Register(ID.UpgradeCache, new HarvestableDefinition(destroyOnHarvest: false));

        Loot rockPile = new Loot(ID.RockPile);
        rockPile.Add(1f, 2, ID.Gravel);
        rockPile.Add(0.5f, 1, ID.Gravel);
        rockPile.Add(0.8f, 1, ID.Flint);
        rockPile.Add(0.3f, 1, ID.IronChunks);
        rockPile.Add(0.1f, 1, ID.Geode);
        Register(ID.RockPile, new HarvestableDefinition(rockPile, requiredTool: OperationType.Mining));
    }

    /// <summary>Register (or override) a harvestable definition.</summary>
    public static void Register(ID id, HarvestableDefinition definition)
    {
        Map[id] = definition;
    }

    /// <summary>Get the definition for a harvestable, or null if it isn't one.</summary>
    public static HarvestableDefinition Get(ID id)
    {
        return Map.GetValueOrDefault(id);
    }
}
