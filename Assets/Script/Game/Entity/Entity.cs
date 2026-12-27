using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
public class Entity
{ 
        public static readonly Dictionary<ID, Entity> Dictionary = new Dictionary<ID, Entity>();
        
        public Vector3 Bounds;
        public ID PrefabName;
        public Type Machine;
        /// <summary>Info factory for entities whose machine type is shared by several ids
        /// (e.g. every armed brute spawns <see cref="HostileMeleeMachine"/>). Null falls
        /// back to the machine type's static CreateInfo().</summary>
        public Func<Info> InfoFactory;
        /// <summary>Combat data for the shared hostile melee brain.</summary>
        public MeleeEnemy Melee;
        public int Collision;
        public bool StaticLoad;
        public Vector3 SpawnOffset;
        /// <summary>NavMap value this static entity writes when placed (Block for most structures, Door for doors).</summary>
        public byte NavValue = NavMap.Block;
        
        public static Vector3 MidAir = new Vector3(0.5f, 0.3f, 0.5f);
        public static Vector3 Floor = new Vector3(0.5f, 0f, 0.5f);

        private const float ToolDropChance = 0.05f;
          
        
        private static readonly Entity Block = new Entity
        {
                Bounds = Vector3Int.one,
                Collision = Main.IndexSemiCollide,
                PrefabName = ID.BlockPrefab,
                Machine = typeof(BlockMachine),
                StaticLoad = true,
                SpawnOffset = Floor,
        }; 
        // The mining box is a non-solid overlay on an existing block — it owns no
        // collision or nav of its own, so the block underneath keeps its nav intact.
        private static readonly Entity MiningBoxEntity = new Entity
        {
                Bounds = Vector3Int.one,
                Collision = Main.IndexNoCollide,
                PrefabName = ID.BlockPrefab,
                Machine = typeof(BlockMachine),
                StaticLoad = true,
                SpawnOffset = Floor,
        }; 
        public static void Initialize()
        {
                Loot loot;

                AddStructure<PineTreeMachine>(ID.PineTree, new Vector3Int(1, 3, 1), Main.IndexCollide);
                loot = new (ID.PineTree);
                loot.Add(1, 4, ID.Wood);
                loot.Add(0.5f, 1, ID.Wood);
                loot.Add(0.5f, 1, ID.Acorn);
                loot.Add(1, 1, ID.Sticks);
                loot.Add(0.7f, 1, ID.Sticks);
                loot.Add(0.5f, 1, ID.Sticks);

                AddStructure<BirchTreeMachine>(ID.BirchTree, new Vector3Int(1, 3, 1), Main.IndexCollide);
                loot = new (ID.BirchTree);
                loot.Add(1, 6, ID.Wood);
                loot.Add(0.8f, 2, ID.Wood);
                loot.Add(0.6f, 1, ID.Acorn);
                loot.Add(1, 1, ID.Sticks);
                loot.Add(0.7f, 1, ID.Sticks);
                loot.Add(0.5f, 1, ID.Sticks);
                
                AddStructure<OakTreeMachine>(ID.OakTree, new Vector3Int(1, 3, 1), Main.IndexCollide);
                loot = new (ID.OakTree);
                loot.Add(1, 8, ID.Wood);
                loot.Add(0.8f, 3, ID.Wood);
                loot.Add(0.6f, 1, ID.Acorn);
                loot.Add(1, 1, ID.Sticks);
                loot.Add(0.7f, 1, ID.Sticks);
                
                AddStructure<StoneBoulderMachine>(ID.StoneBoulder, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.StoneBoulder);
                loot.Add(1, 3, ID.Gravel);
                loot.Add(0.7f, 2, ID.Gravel);
                loot.Add(1, 1, ID.Flint);
                loot.Add(0.7f, 1, ID.Flint);
                loot.Add(0.5f, 1, ID.Flint);
                loot.Add(0.15f, 1, ID.Geode);
                loot.Add(0.15f, 1, ID.LeadChunks);

                AddStructure<MeteorMachine>(ID.Meteor, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.Meteor);
                loot.Add(1, 3, ID.Meteorite);
                loot.Add(0.7f, 2, ID.Meteorite);
                loot.Add(0.5f, 1, ID.IronChunks);
                loot.Add(0.5f, 1, ID.LeadChunks);
                loot.Add(0.5f, 1, ID.LeadChunks);

                AddStructure<SandPileMachine>(ID.SandPile, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.SandPile);
                loot.Add(1, 2, ID.Sand);
                loot.Add(0.7f, 1, ID.Sand);
                loot.Add(0.5f, 1, ID.Gravel);
                loot.Add(0.5f, 1, ID.Flint);
                loot.Add(0.1f, 1, ID.Geode);

                AddStructure<SandDebrisMachine>(ID.SandDebris, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.SandDebris);
                loot.Add(1, 2, ID.Sand);
                loot.Add(0.7f, 1, ID.Sand);
                loot.Add(0.5f, 1, ID.Mud);
                loot.Add(0.3f, 1, ID.Flint);
                loot.Add(0.1f, 1, ID.Geode);

                AddStructure<RockPileMachine>(ID.RockPile, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);

                AddStructure<IronBoulderMachine>(ID.IronBoulder, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.IronBoulder);
                loot.Add(1, 3, ID.IronChunks);
                loot.Add(0.7f, 2, ID.IronChunks);
                loot.Add(0.5f, 1, ID.Gravel);
                loot.Add(0.3f, 1, ID.Flint);
                loot.Add(0.1f, 1, ID.Geode);

                AddStructure<CoalBoulderMachine>(ID.CoalBoulder, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.CoalBoulder);
                loot.Add(1, 3, ID.Charcoal);
                loot.Add(0.7f, 2, ID.Charcoal);
                loot.Add(0.5f, 1, ID.Gravel);

                AddStructure<LeadBoulderMachine>(ID.LeadBoulder, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.LeadBoulder);
                loot.Add(1, 3, ID.LeadChunks);
                loot.Add(0.7f, 2, ID.LeadChunks);
                loot.Add(0.5f, 1, ID.Gravel);
                loot.Add(0.15f, 1, ID.Geode);

                AddStructure<HarvestableMachine>(ID.FallenTree, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<HarvestableMachine>(ID.MudPile, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                
                AddStructure<ComputerMachine>(ID.Computer, Vector3Int.one, Main.IndexCollide);
                AddStructure<ToolbenchMachine>(ID.Workbench, Vector3Int.one, Main.IndexCollide);
                AddStructure<CarpenterWorkbenchMachine>(ID.CarpenterWorkbench, Vector3Int.one, Main.IndexCollide);
                AddStructure<LoomMachine>(ID.Loom, Vector3Int.one, Main.IndexCollide);
                AddStructure<FurnaceMachine>(ID.Furnace, Vector3Int.one, Main.IndexCollide);
                AddStructure<SmelterMachine>(ID.Smelter, Vector3Int.one, Main.IndexCollide);
                AddStructure<StonecutterMachine>(ID.Stonecutter, Vector3Int.one, Main.IndexCollide);
                AddStructure<CampfireMachine>(ID.Campfire, Vector3Int.one, Main.IndexCollide);
                AddStructure<GrillMachine>(ID.Grill, Vector3Int.one, Main.IndexCollide);
                AddStructure<SawmillMachine>(ID.Sawmill, Vector3Int.one, Main.IndexCollide);
                AddStructure<MasonryWorkbenchMachine>(ID.MasonryWorkbench, Vector3Int.one, Main.IndexCollide);
                AddStructure<AnvilMachine>(ID.Anvil, Vector3Int.one, Main.IndexCollide);
                AddStructure<FieldStationMachine>(ID.FieldStation, Vector3Int.one, Main.IndexCollide);
                AddStructure<ConstructionStationMachine>(ID.ConstructionStation, Vector3Int.one, Main.IndexCollide);
                AddStructure<PulverizerMachine>(ID.Pulverizer, Vector3Int.one, Main.IndexCollide);
                AddStructure<RefineryMachine>(ID.Refinery, Vector3Int.one, Main.IndexCollide);
                AddStructure<ImprovisedPlanterMachine>(ID.ImprovisedPlanter, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<CrockPotMachine>(ID.CrockPot, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<PondMachine>(ID.Pond, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<SprinklerMachine>(ID.Sprinkler, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<LightningRodMachine>(ID.LightningRod, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<WorkbenchMachine>(ID.Desk, Vector3Int.one, Main.IndexCollide);
                AddStructure<DoorMachine>(ID.Door, new Vector3Int(1, 2, 1), Main.IndexCollide, NavMap.Door);
                AddStructure<DungeonDoorMachine>(ID.DungeonDoor, new Vector3Int(1, 2, 1), Main.IndexCollide, NavMap.Door);
                AddStructure<MawDoorMachine>(ID.MawDoor, new Vector3Int(1, 2, 1), Main.IndexCollide, NavMap.Door);
                AddStructure<ThresholdPortalMachine>(ID.Threshold, new Vector3Int(1, 2, 1), Main.IndexCollide, NavMap.Door);
                AddStructure<MawPitMachine>(ID.MawPit, new Vector3Int(2, 1, 2), Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<SpikeTrapMachine>(ID.WoodSpikeTrap, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<SpikeTrapMachine>(ID.MetalSpikeTrap, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<LandmineMachine>(ID.Landmine, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);

                loot = new (ID.Pond);
                loot.Add(1, 2, ID.Gravel);
                loot.Add(0.5f, 1, ID.Sand);

                loot = new (ID.Sprinkler);
                loot.Add(1, 2, ID.Lead);
                loot.Add(0.5f, 1, ID.Steel);

                loot = new (ID.LightningRod);
                loot.Add(1, 2, ID.Lead);
                loot.Add(0.5f, 1, ID.Steel);

                loot = new (ID.MawPit);
                loot.Add(1, 3, ID.Gravel);
                loot.Add(0.5f, 1, ID.Slag);

                loot = new (ID.Landmine);
                loot.Add(1, 1, ID.Steel);
                loot.Add(0.5f, 1, ID.Gunpowder);

                loot = new (ID.Desk);
                loot.Add(1, 3, ID.Wood);
                loot.Add(0.5f, 4, ID.Wood);
                loot.Add(1, 1, ID.Flint);
                loot.Add(0.5f, 1, ID.Flint);

                loot = new (ID.Workbench);
                loot.Add(1, 3, ID.Wood);
                loot.Add(0.5f, 4, ID.Wood);

                loot = new (ID.CarpenterWorkbench);
                loot.Add(1, 3, ID.Wood);
                loot.Add(0.5f, 2, ID.Plank);

                loot = new (ID.Loom);
                loot.Add(1, 2, ID.Plank);
                loot.Add(0.5f, 2, ID.Sticks);
                loot.Add(0.5f, 1, ID.Wool);

                loot = new (ID.Stonecutter);
                loot.Add(0.5f, 1, ID.Steel);
                loot.Add(0.5f, 1, ID.Steel);
                loot.Add(1, 1, ID.Brick);
                loot.Add(0.5f, 2, ID.Brick);
                loot.Add(1, 1, ID.Plank);
                loot.Add(0.5f, 1, ID.Plank);

                loot = new (ID.Sawmill);
                loot.Add(1, 1, ID.Brick);
                loot.Add(0.5f, 2, ID.Brick);
                loot.Add(1, 1, ID.Wood);
                loot.Add(0.5f, 1, ID.Wood);

                loot = new (ID.Campfire);
                loot.Add(1, 1, ID.Gravel);
                loot.Add(0.5f, 1, ID.Gravel);
                loot.Add(1, 3, ID.Wood);
                loot.Add(0.5f, 4, ID.Wood);

                loot = new (ID.Furnace);
                loot.Add(1, 1, ID.Wood);
                loot.Add(0.5f, 1, ID.Wood);
                loot.Add(1, 3, ID.Gravel);
                loot.Add(0.5f, 4, ID.Gravel);

                loot = new (ID.Anvil);
                loot.Add(1, 2, ID.Steel);
                loot.Add(0.5f, 2, ID.Steel);

                loot = new (ID.ImprovisedPlanter);
                loot.Add(1, 2, ID.Wood);
                loot.Add(0.5f, 1, ID.Acorn);
                loot.Add(0.25f, 1, ID.CornSeed);
                loot.Add(0.25f, 1, ID.PumpkinSeed);

                loot = new (ID.CrockPot);
                loot.Add(1, 2, ID.Steel);
                loot.Add(1, 3, ID.Gravel);

                loot = new (ID.FieldStation);
                loot.Add(1, 2, ID.Wood);
                loot.Add(0.5f, 2, ID.Sticks);

                loot = new (ID.ConstructionStation);
                loot.Add(1, 4, ID.Wood);
                loot.Add(0.5f, 4, ID.Sticks);
                loot.Add(0.5f, 1, ID.Gravel);

                loot = new (ID.Pulverizer);
                loot.Add(1, 2, ID.Steel);
                loot.Add(0.5f, 2, ID.Steel);
                loot.Add(1, 2, ID.Gravel);

                loot = new (ID.Refinery);
                loot.Add(1, 3, ID.Steel);
                loot.Add(0.5f, 2, ID.Glass);
                loot.Add(1, 4, ID.Gravel);
                
                AddStructure<BasicChestMachine>(ID.Chest, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.Chest);
                loot.Add(1, 1, ID.IronChunks);
                loot.Add(0.6f, 2, ID.Steel);
                loot.Add(0.6f, 2, ID.Copper);
                loot.Add(1, 3, ID.Slag); 
                loot.Add(0.7f, 1, ID.Charcoal, ID.Flint);
                loot.Add(1, 1, ID.Spear, ID.LeadHatchet); 
                loot.Add(0.35f, 1, ID.OldRadio); 

                // A scavenger camp's stash: scrap and improvised gear, not a raider warband's kit.
                AddStructure<ScavCampChestMachine>(ID.ScavCampChest, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.ScavCampChest);
                loot.Add(1, 3, ID.Sticks);
                loot.Add(0.8f, 2, ID.Flint);
                loot.Add(0.6f, 1, ID.Charcoal);
                loot.Add(0.5f, 1, ID.Copper);
                loot.Add(0.4f, 1, ID.IronChunks);
                loot.Add(0.6f, 3, ID.Arrow);
                loot.Add(0.4f, 1, ID.ShortBow, ID.LeadHatchet);

                AddStructure<DungeonChestMachine>(ID.DungeonChest, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.DungeonChest);
                loot.Add(1, 1, ID.IronChunks);
                loot.Add(0.6f, 2, ID.Steel);
                loot.Add(0.6f, 2, ID.Copper);
                loot.Add(1, 3, ID.Slag);
                loot.Add(0.7f, 1, ID.Charcoal, ID.Flint);
                loot.Add(1, 1, ID.Spear, ID.LeadHatchet);
                loot.Add(0.35f, 1, ID.OldRadio);

                // A sealed chest guarded by a Cyclops boss — see CyclopsChestMachine.
                AddStructure<CyclopsChestMachine>(ID.CyclopsChest, Vector3Int.one, Main.IndexCollide);

                AddStructure<SkeletonMachine>(ID.Skeleton, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<UpgradeCacheMachine>(ID.UpgradeCache, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                
                AddStructure<HarvestableMachine>(ID.Bush, Vector3Int.one, Main.IndexNoCollide);
                // Harvestable plants need a non-zero bounds so a collider is added
                // for raycast interaction (they stay on NoCollide so they don't block movement).
                AddStructure<HarvestableMachine>(ID.Grass, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.Deathcap, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.Orchids, Vector3Int.one, Main.IndexNoCollide);   
                AddStructure<HarvestableMachine>(ID.Tulips, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.Daisies, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.OysterShrooms, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.Toadstool, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<HarvestableMachine>(ID.Cotton, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<BedMachine>(ID.Bed, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<SignMachine>(ID.Sign, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.Bed);
                loot.Add(1, 3, ID.Fabric);
                loot.Add(1, 3, ID.Plank);
                loot = new (ID.Sign);
                loot.Add(1, 2, ID.Plank);
                loot.Add(1, 2, ID.Sticks);
                AddStructure<PortalMachine>(ID.Portal, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<HarvestableMachine>(ID.Table, Vector3Int.one, Main.IndexCollide);
                // Burn results — spawned when flammable objects burn out.
                AddStructure<BurnedTreeMachine>(ID.BurnedTree, new Vector3Int(1, 2, 1), Main.IndexCollide);
                loot = new (ID.BurnedTree);
                loot.Add(1, 3, ID.Charcoal);
                loot.Add(0.5f, 2, ID.Charcoal);
                AddStructure<RubbleMachine>(ID.Rubble, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                AddStructure<CharredRubbleMachine>(ID.CharredRubble, Vector3Int.one, Main.IndexSemiCollide, NavMap.Semi);
                loot = new (ID.Rubble);
                loot.Add(1, 1, ID.Gravel);
                loot.Add(0.5f, 1, ID.Gravel);
                loot = new (ID.CharredRubble);
                loot.Add(1, 1, ID.Gravel);
                loot.Add(0.5f, 1, ID.Gravel);
                AddStructure<LampMachine>(ID.Lamp, Vector3Int.one, Main.IndexCollide);
                AddStructure<TorchStandMachine>(ID.TorchStand, Vector3Int.one, Main.IndexCollide);
                AddStructure<GeneratorMachine>(ID.Generator, Vector3Int.one, Main.IndexCollide);
                AddStructure<OwlStatueMachine>(ID.OwlStatue, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.OwlStatue);
                loot.Add(1, 2, ID.Gravel);
                loot.Add(0.5f, 2, ID.Gravel);

                AddStructure<BulletinBoardMachine>(ID.BulletinBoard, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.BulletinBoard);
                loot.Add(1, 2, ID.Plank);
                loot.Add(0.5f, 2, ID.Sticks);

                AddStructure<HeadstoneMachine>(ID.Headstone, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.Headstone);
                loot.Add(1, 1, ID.Gravel);

                AddStructure<SpiderNestMachine>(ID.SpiderNest, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.SpiderNest);
                loot.Add(1, 2, ID.Foul);

                AddStructure<OldPotMachine>(ID.OldPot, Vector3Int.one, Main.IndexCollide);

                AddStructure<BarrelMachine>(ID.OilBarrel, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.OilBarrel);
                loot.Add(1, 1, ID.Steel);
                loot.Add(0.5f, 2, ID.Plank);
                loot.Add(0.4f, 1, ID.Brick);

                AddStructure<BarrelMachine>(ID.Barrel, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.Barrel);
                loot.Add(1, 2, ID.Plank);
                loot.Add(0.5f, 1, ID.Steel);

                AddStructure<HiveMachine>(ID.Hive, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.Hive);
                loot.Add(1, 2, ID.BucketOfHoney);

                AddStructure<ChickenNestMachine>(ID.ChickenNest, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.ChickenNest);
                loot.Add(1, 2, ID.Sticks);

                AddStructure<ScavTentMachine>(ID.ScavTent, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.ScavTent);
                loot.Add(1, 2, ID.Fabric);
                loot.Add(0.5f, 1, ID.Fabric);

                AddStructure<MercenaryTentMachine>(ID.MercenaryTent, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.MercenaryTent); // the mercenary tent drops nothing — hiring is the point

                AddStructure<SpiderWebMachine>(ID.SpiderWeb, Vector3Int.one, Main.IndexNoCollide);
                AddStructure<OldRadioMachine>(ID.OldRadio, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.OldRadio);
                AddStructure<ScarecrowMachine>(ID.Scarecrow, Vector3Int.one, Main.IndexCollide);
                loot = new (ID.Scarecrow);
                loot.Add(1, 2, ID.Steel);
                loot.Add(0.5f, 1, ID.Steel);
                loot.Add(1, 2, ID.Brick);
                AddStructure<DriedWellMachine>(ID.DriedWell, Vector3Int.one, Main.IndexCollide);
                AddStructure<ChairMachine>(ID.Chair, Vector3Int.one, Main.IndexCollide);
                AddStructure<BookshelfMachine>(ID.Bookshelf, Vector3Int.one, Main.IndexCollide);
                AddStructure<ShelfMachine>(ID.Shelf, Vector3Int.one, Main.IndexCollide);
                AddStructure<ToolRackMachine>(ID.ToolRack, Vector3Int.one, Main.IndexCollide);
                AddStructure<LockboxMachine>(ID.Lockbox, Vector3Int.one, Main.IndexCollide);
                AddStructure<WoodenCrateMachine>(ID.WoodenCrate, Vector3Int.one, Main.IndexCollide);
                loot.Add(0.5f, 1, ID.Glass);
                loot = new (ID.Shelf);
                loot.Add(1, 1, ID.Shelf);
                loot = new (ID.ToolRack);
                loot.Add(1, 1, ID.ToolRack);
                loot = new (ID.Door);
                loot.Add(1, 2, ID.Plank);
                loot.Add(0.5f, 1, ID.Plank);
                loot = new (ID.Lamp);
                loot.Add(1, 1, ID.Glass);
                loot.Add(0.5f, 2, ID.Glass);
                loot.Add(1, 2, ID.Plank);
                loot.Add(0.7f, 1, ID.Stake); 
                loot = new (ID.Generator);
                loot.Add(1, 1, ID.Copper);
                loot.Add(1, 1, ID.Glass);
                loot.Add(0.5f, 2, ID.Stake); 
                 
                AddMob<PlayerMachine>(ID.Player);
                // Delvers are player-like AI-only entities (never human-controlled),
                // persisted in the save's player list via PlayerInfo.IsDelver.
                AddMob<DelverMachine>(ID.Delver);
                // Pets are animal companions: they trail the party and haul the wagon train.
                // They are persisted in the save's pet list rather than the party.
                AddMob<PetMachine>(ID.Pet);
                loot = new (ID.Pet); // the pet drops nothing
                // The horse is the same kind of pet, but hauls a wagon far harder.
                AddMob<HorseMachine>(ID.Horse);
                loot = new (ID.Horse); // the horse drops nothing

                AddMob<ScoutMachine>(ID.Chito); 
                loot = new (ID.Chito);
                loot.Add(0.7f, 5, ID.Bullet); 
                loot.Add(0.4f, 2, ID.Gunpowder); 
                loot.Add(ToolDropChance, 1, ID.Pistol); 
                
                AddMob<ScoutMachine>(ID.Yuuri);
                loot = new (ID.Yuuri);
                loot.Add(0.7f, 5, ID.Bullet);  
                loot.Add(0.4f, 2, ID.Gunpowder);  
                loot.Add(ToolDropChance, 1, ID.Pistol);  

                AddMob<SheepMachine>(ID.Sheep);
                loot = new (ID.Sheep);
                loot.Add(1, 1, ID.Meat);  
                loot.Add(0.5f, 1, ID.Meat);  
                loot.Add(0.5f, 1, ID.Wool); 
                loot.Add(0.5f, 1, ID.Wool); 
                loot.Add(0.5f, 1, ID.Wool); 

                AddMob<ChickMachine>(ID.Chick);
                loot = new (ID.Chick); // chicks drop nothing

                AddMob<HenMachine>(ID.Hen);
                loot = new (ID.Hen);
                loot.Add(1, 1, ID.Foul);
                loot.Add(0.5f, 1, ID.Foul);
                loot.Add(0.4f, 1, ID.Egg);

                AddMob<RoosterMachine>(ID.Rooster);
                loot = new (ID.Rooster);
                loot.Add(1, 1, ID.Foul);
                loot.Add(0.5f, 1, ID.Foul);

                AddMob<GuideMachine>(ID.Guide);
                loot = new (ID.Guide); // the guide drops nothing

                AddMob<BoundNPCMachine>(ID.BoundNPC);
                loot = new (ID.BoundNPC); // the bound NPC drops nothing

                AddMob<MerchantMachine>(ID.Merchant);
                loot = new (ID.Merchant); // the merchant drops nothing

                AddMob<CollectorMachine>(ID.Collector);
                loot = new (ID.Collector); // the collector drops nothing

                AddMob<ExchangerMachine>(ID.Exchanger);
                loot = new (ID.Exchanger); // the money changer drops nothing

                AddMob<QuestmasterMachine>(ID.Questmaster);
                loot = new (ID.Questmaster); // the questmaster drops nothing

                AddMob<MercenaryMachine>(ID.Mercenary);
                loot = new (ID.Mercenary); // the mercenary drops nothing

                AddMob<NomadMachine>(ID.Nomad);
                loot = new (ID.Nomad); // the nomads drop nothing

                AddMob<CaravanMachine>(ID.Caravan);
                loot = new (ID.Caravan); // the caravan drops nothing

                AddMob<CarriageMachine>(ID.Carriage);
                loot = new (ID.Carriage); // the carriage keeps its cargo in its own storage

                AddMob<CowMachine>(ID.Cow);
                loot = new (ID.Cow);
                loot.Add(1, 2, ID.Meat);
                loot.Add(0.5f, 1, ID.Meat);
                
                AddMob<LatcherMachine>(ID.Latcher);
                loot = new (ID.Latcher);
                loot.Add(0.5f, 6, ID.Sticks); 

                AddMob<TickMachine>(ID.Tick);
                loot = new (ID.Tick);

                AddMob<ScreamerMachine>(ID.Screamer);
                loot = new (ID.Screamer); // the screamer drops nothing

                AddMob<AllyLatcherMachine>(ID.AllyLatcher,
                        () => new EnemyInfo
                        {
                                HealthMax = 24, DistAttack = 8, DistAlert = 12, PathJump = 2, PathAir = 6,
                                SpeedGround = 12, SpeedAir = 9, JumpVelocity = 12,
                        });
                loot = new (ID.AllyLatcher);
                loot.Add(0.5f, 6, ID.Sticks);

                AddMob<LootMimicMachine>(ID.LootMimic,
                        LootMimicMachine.CreateInfo,
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 3, Knockback = 10, CritChance = 10, Radius = 0.8f,
                                },
                        });
                Dictionary[ID.LootMimic].Collision = Main.IndexNoCollide;
                loot = new (ID.LootMimic);
                loot.Add(1, 1, ID.Heart);

                AddMob<PocketThiefMachine>(ID.Thief);
                loot = new (ID.Thief);
                loot.Add(0.5f, 2, ID.Sticks);

                AddStructure<HealerTotemMachine>(ID.HealerTotem, Vector3Int.one, Main.IndexCollide);

                AddMob<ScavengerScoutMachine>(ID.ScavengerScout);
                loot = new (ID.ScavengerScout); // the scout drops nothing

                AddMob<ChargerMachine>(ID.Raider,
                        () => new EnemyInfo { HealthMax = 32, DistRoam = 7, DistAlert = 12, DistDisengage = 18 },
                        new MeleeEnemy { Weapon = ID.SteelSword, EvadeChance = 0.1f });
                loot = new (ID.Raider);
                loot.Add(ToolDropChance, 1, ID.SteelSword, ID.DiamondAxe); 

                AddMob<ShielderMachine>(ID.RaiderGuard,
                        () => new EnemyInfo { HealthMax = 32, DistAlert = 10, DistDisengage = 20, DistRoam = 2 },
                        new MeleeEnemy { Weapon = ID.SteelSword, EvadeChance = 0.1f });
                loot = new (ID.RaiderGuard);
                loot.Add(ToolDropChance, 1, ID.SteelSword, ID.DiamondAxe); 

                // Scavengers: raiders' weaker kin — half the health, crude tools and a shortbow.
                AddMob<HostileMeleeMachine>(ID.Scavenger,
                        () => new EnemyInfo
                        {
                                HealthMax = 16, DistRoam = 7, DistAlert = 10, DistDisengage = 15,
                        },
                        new MeleeEnemy { Weapon = ID.LeadHatchet });
                loot = new (ID.Scavenger);
                loot.Add(ToolDropChance, 1, ID.LeadHatchet);
                loot.Add(0.5f, 2, ID.Sticks);
                loot.Add(0.3f, 1, ID.Flint);

                AddMob<ScavengerArcherMachine>(ID.ScavengerArcher);
                loot = new (ID.ScavengerArcher);
                loot.Add(ToolDropChance, 1, ID.ShortBow);
                loot.Add(0.6f, 3, ID.Arrow);
                loot.Add(0.3f, 1, ID.Sticks);
                
                AddMob<SlimeMachine>(ID.Slime);
                loot = new (ID.Slime); // the slime drops nothing; its split babies carry the cytoplasm

                AddMob<BabySlimeMachine>(ID.BabySlime);
                loot = new (ID.BabySlime);
                loot.Add(0.9f, 1, ID.Cytoplasm);
                loot.Add(0.3f, 1, ID.Cytoplasm);
                
                AddMob<HarpyMachine>(ID.Harpy);
                loot = new (ID.Harpy);
                loot.Add(1, 2, ID.Foul);  
                loot.Add(0.5f, 1, ID.Wool);  

                AddMob<HostileMeleeMachine>(ID.Bear,
                        () => new EnemyInfo
                        {
                                HealthMax = 84, DistAttack = 2, DistAlert = 16, DistDisengage = 18,
                                DistRoam = 6, SpeedGround = 4, SpeedAir = 6, PathJump = 2, PathAir = 4,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 6, Knockback = 14, CritChance = 10, Radius = 0.9f,
                                },
                        });
                loot = new (ID.Bear);
                loot.Add(1, 2, ID.Meat);
                loot.Add(0.5f, 1, ID.Meat);
                loot.Add(0.4f, 1, ID.Foul);

                AddMob<HostileMeleeMachine>(ID.Watchdog,
                        () => new EnemyInfo
                        {
                                HealthMax = 84, DistAttack = 2, DistAlert = 16, DistDisengage = 18,
                                DistRoam = 6, SpeedGround = 5, SpeedAir = 7, PathJump = 2, PathAir = 4,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 4, Knockback = 12, CritChance = 10, Radius = 0.9f,
                                },
                                // Predicts melee swings and dodges back out of range.
                                Setup = mob => mob.AddModule(new MeleeDodgeModule()),
                        });
                loot = new (ID.Watchdog);
                loot.Add(1, 2, ID.Meat);
                loot.Add(0.5f, 1, ID.Meat);
                loot.Add(0.4f, 1, ID.Foul);

                AddMob<SpiderMachine>(ID.Spider);
                loot = new (ID.Spider);
                loot.Add(1, 2, ID.SpiderWeb);   

                AddMob<ViperMachine>(ID.Viper);
                loot = new (ID.Viper);
                loot.Add(1, 2, ID.SpiderWeb);
                loot.Add(0.5f, 1, ID.BloodBlack);

                AddMob<SawbladeMachine>(ID.Sawblade);
                loot = new (ID.Sawblade);
                loot.Add(1, 1, ID.Steel);
                loot.Add(0.5f, 1, ID.Brick);

                AddMob<BallistaMachine>(ID.Ballista);
                loot = new (ID.Ballista);
                loot.Add(1, 1, ID.Steel);
                loot.Add(0.5f, 1, ID.Brick);

                AddMob<TurretMachine>(ID.Turret);
                loot = new (ID.Turret);
                loot.Add(0.7f, 5, ID.Bullet);
                loot.Add(0.4f, 2, ID.Gunpowder);
                loot.Add(ToolDropChance, 1, ID.Pistol);

                AddMob<LichMachine>(ID.Lich,
                        () => new EnemyInfo
                        {
                                Boss = true, KnockBackResistance = 0.2f,
                                HealthMax = 360, DistAttack = 2, DistAlert = 30, DistDisengage = 30,
                                DistRoam = 5, SpeedGround = 0.8f, SpeedAir = 1.0f, SpeedLogic = 0.8f,
                                PathJump = 1, PathAir = 3, Defense = 2,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 12, Knockback = 12, CritChance = 10, Radius = 1.1f,
                                },
                        });
                loot = new (ID.Lich);
                loot.Add(1, 3, ID.DiamondAxe);
                loot.Add(0.5f, 2, ID.Meat);
                loot.Add(0.3f, 1, ID.OldRadio);   

                AddMob<HostileMeleeMachine>(ID.Cyclops,
                        () => new EnemyInfo
                        {
                                Boss = true, KnockBackResistance = 0.15f,
                                HealthMax = 400, DistAttack = 2, DistAlert = 7, DistDisengage = 16,
                                DistRoam = 4, SpeedGround = 2.5f, SpeedAir = 3f, SpeedLogic = 2.6f,
                                PathJump = 1, PathAir = 3,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 10, Knockback = 14, CritChance = 10, Radius = 1.4f,
                                },
                        });
                loot = new (ID.Cyclops);
                loot.Add(1, 2, ID.DiamondAxe);
                loot.Add(0.7f, 1, ID.Gold);
                loot.Add(0.5f, 3, ID.Meat);
                loot.Add(0.4f, 1, ID.OldRadio);

                AddMob<TreeMimicMachine>(ID.TreeMimic);
                loot = new (ID.TreeMimic);
                loot.Add(1, 2, ID.Wood);
                loot.Add(0.5f, 1, ID.Wood);
                loot.Add(0.4f, 1, ID.Acorn);
                loot.Add(0.3f, 1, ID.Sticks);
                loot.Add(0.5f, 1, ID.MourningWood);

                AddMob<FlowerMimicMachine>(ID.FlowerMimic);
                Dictionary[ID.FlowerMimic].Collision = Main.IndexNoCollide;
                loot = new (ID.FlowerMimic);
                loot.Add(1, 1, ID.Orchids, ID.Tulips, ID.Daisies);
                loot.Add(0.5f, 1, ID.Orchids, ID.Tulips, ID.Daisies);
                loot.Add(0.3f, 1, ID.CornSeed, ID.PumpkinSeed);

                AddMob<MannequinMachine>(ID.Mannequin);
                loot = new (ID.Mannequin);
                loot.Add(1, 1, ID.Foul);
                loot.Add(0.5f, 1, ID.Foul);
                loot.Add(0.3f, 1, ID.Fabric);

                AddMob<VisitorMachine>(ID.Visitor);
                loot = new (ID.Visitor); // the visitor drops nothing

                // Lone survivors met through random encounters (see EncounterDirector).
                AddMob<WoundedDelverMachine>(ID.WoundedDelver);
                loot = new (ID.WoundedDelver); // drops nothing

                AddMob<DeserterMachine>(ID.Deserter);
                loot = new (ID.Deserter); // drops nothing

                AddMob<PilgrimMachine>(ID.Pilgrim);
                loot = new (ID.Pilgrim); // drops nothing

                AddMob<RenegadeCultistMachine>(ID.RenegadeCultist);
                loot = new (ID.RenegadeCultist); // drops nothing

                AddMob<StarvingStrangerMachine>(ID.StarvingStranger);
                loot = new (ID.StarvingStranger); // drops nothing

                // Travellers who ask for goods and pay for them (see RequestNPCMachine).
                AddMob<FamishedBeggarMachine>(ID.FamishedBeggar);
                loot = new (ID.FamishedBeggar); // drops nothing

                AddMob<ScrapTinkerMachine>(ID.ScrapTinker);
                loot = new (ID.ScrapTinker); // drops nothing

                AddMob<ShrineHermitMachine>(ID.ShrineHermit);
                loot = new (ID.ShrineHermit); // drops nothing

                AddMob<HunterMachine>(ID.Hunter);
                loot = new (ID.Hunter); // drops nothing

                AddMob<VampireMachine>(ID.Vampire);
                loot = new (ID.Vampire);
                loot.Add(0.3f, 1, ID.BloodBlack);
                loot.Add(0.1f, 1, ID.Foul);

                AddMob<DemonEyeMachine>(ID.DemonEye);
                loot = new (ID.DemonEye);
                loot.Add(1, 1, ID.Foul);
                loot.Add(0.3f, 1, ID.Cytoplasm);

                AddMob<HornetMachine>(ID.Hornet);
                loot = new (ID.Hornet); // the hornet drops nothing

                AddMob<PigeonMachine>(ID.Pigeon);
                loot = new (ID.Pigeon); // the pigeon drops nothing

                AddMob<CrowMachine>(ID.Crow);
                loot = new (ID.Crow);
                loot.Add(1, 1, ID.Foul);
                loot.Add(0.4f, 1, ID.Foul);

                AddMob<GnomeMachine>(ID.Gnome);
                loot = new (ID.Gnome); // the gnome drops the item it carries on death

                AddMob<RatMachine>(ID.Rat);
                loot = new (ID.Rat); // the rat drops nothing

                AddMob<BerserkerMachine>(ID.Congregant,
                        () => new BerserkerInfo
                        {
                                HealthMax = 36, DistAlert = 12, DistDisengage = 18, DistRoam = 6,
                                SpeedGround = 4, SpeedAir = 5,
                        },
                        new MeleeEnemy { Weapon = ID.CrudeHatchet });
                loot = new (ID.Congregant);
                loot.Add(ToolDropChance, 1, ID.CrudeHatchet);
                loot.Add(0.3f, 1, ID.Foul);

                AddMob<ArtilleryMachine>(ID.Acolyte,
                        () => new EnemyInfo
                        {
                                HealthMax = 36, DistAlert = 12, DistDisengage = 18, DistRoam = 6,
                                SpeedGround = 4, SpeedAir = 5,
                        },
                        new MeleeEnemy { Weapon = ID.Torch });
                loot = new (ID.Acolyte);
                loot.Add(ToolDropChance, 1, ID.Torch);
                loot.Add(0.3f, 1, ID.Foul);

                AddMob<AmbusherMachine>(ID.Heretic,
                        () => new EnemyInfo
                        {
                                HealthMax = 32, DistAlert = 12, DistDisengage = 18, DistRoam = 6,
                                SpeedGround = 5, SpeedAir = 6,
                        },
                        new MeleeEnemy { Weapon = ID.Dagger });
                loot = new (ID.Heretic);
                loot.Add(ToolDropChance, 1, ID.Dagger);
                loot.Add(0.3f, 1, ID.Foul);

                AddMob<CultistMachine>(ID.Cultist);
                loot = new (ID.Cultist);
                loot.Add(0.5f, 1, ID.Foul);
                loot.Add(0.3f, 1, ID.BloodBlack);

                AddMob<HostileMeleeMachine>(ID.Thrall,
                        () => new EnemyInfo
                        {
                                HealthMax = 16, DistAttack = 1, DistAlert = 64, DistDisengage = 96,
                                DistRoam = 5, SpeedGround = 4, SpeedAir = 5, PathJump = 1, PathAir = 3,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 1, Knockback = 6, CritChance = 5, Radius = 0.7f,
                                },
                        });
                loot = new (ID.Thrall); // the thrall drops nothing

                AddMob<RisenMachine>(ID.Risen,
                        () => new EnemyInfo
                        {
                                HealthMax = 28, DistAttack = 2, DistAlert = 64, DistDisengage = 96,
                                DistRoam = 5, SpeedGround = 4, SpeedAir = 5, PathJump = 1, PathAir = 3,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 4, Knockback = 8, CritChance = 5, Radius = 0.7f,
                                },
                        });
                loot = new (ID.Risen);
                loot.Add(0.4f, 1, ID.Foul);
                loot.Add(0.2f, 1, ID.OrganBone);

                AddMob<UndeadMachine>(ID.Undead,
                        () => new EnemyInfo
                        {
                                HealthMax = 10, DistAttack = 2, DistAlert = 16, DistDisengage = 32,
                                DistRoam = 8, SpeedGround = 1.5f, SpeedAir = 2, PathJump = 1, PathAir = 3,
                        },
                        new MeleeEnemy
                        {
                                Projectile = new ContactDamageProjectileInfo
                                {
                                        Damage = 1, Knockback = 4, CritChance = 5, Radius = 0.7f,
                                },
                        });
                loot = new (ID.Undead); // the undead drops nothing

                AddMob<WitnessedMachine>(ID.Witnessed);
                loot = new (ID.Witnessed);
                loot.Add(0.7f, 1, ID.Gunpowder);
                loot.Add(0.4f, 1, ID.Foul);

                AddMob<BloaterMachine>(ID.Bloater);
                loot = new (ID.Bloater);
                loot.Add(0.7f, 1, ID.Sulphur);
                loot.Add(0.4f, 1, ID.Foul);

                AddMob<MaggotEggMachine>(ID.MaggotEgg);
                loot = new (ID.MaggotEgg);
                loot.Add(0.6f, 1, ID.Egg);
                loot.Add(0.3f, 1, ID.Foul);

                AddMob<MaggotMachine>(ID.Maggot);
                loot = new (ID.Maggot);

                AddMob<MoleMachine>(ID.Mole);
                loot = new (ID.Mole);
                loot.Add(0.4f, 1, ID.Meat);
                loot.Add(0.3f, 1, ID.Foul);

                AddMob<GiantWormMachine>(ID.GiantWorm);
                loot = new (ID.GiantWorm);
                loot.Add(1, 2, ID.Gold);
                loot.Add(1, 2, ID.Meat);
                loot.Add(0.5f, 1, ID.OrganIntestines);

                AddMob<GiantWormSegmentMachine>(ID.GiantWormSegment);

                AddMob<BaelMachine>(ID.Bael);
                loot = new (ID.Bael);
                loot.Add(1, 2, ID.Gold);
                loot.Add(0.5f, 1, ID.CradleOfBlood);
                loot.Add(0.7f, 1, ID.Steel);

                Dictionary.Add(ID.ItemPrefab, new Entity
                {
                        Bounds = Vector3Int.zero,
                        Collision = Main.IndexNoCollide,
                        PrefabName = ID.ItemPrefab,
                        Machine = typeof(ItemMachine),
                        StaticLoad = false,
                        SpawnOffset = MidAir
                });
                 
        }

        private static void AddMob<T>(ID id, Func<Info> infoFactory = null, MeleeEnemy melee = null) where T : EntityMachine
        {
                Dictionary.Add(id, new Entity
                {
                        Bounds = Vector3.one * 0.7f,
                        Collision = Main.IndexSemiCollide,
                        PrefabName = ID.MobPrefab,
                        Machine = typeof(T),
                        StaticLoad = false,
                        SpawnOffset = MidAir,
                        InfoFactory = infoFactory,
                        Melee = melee,
                });
        }

        private static void AddStructure<T>(ID id, Vector3Int bounds, int collision, byte navValue = NavMap.Block) where T : EntityMachine
        {
                Dictionary.Add(id, new Entity
                {
                        Bounds = bounds,
                        Collision = collision,
                        PrefabName = ID.StructurePrefab,
                        Machine = typeof(T),
                        StaticLoad = true,
                        SpawnOffset = Floor,
                        NavValue = navValue,
                });
        }
 
        public static void AddBlock(ID id)
        {
                Dictionary.Add(id, id == ID.MiningBox ? MiningBoxEntity : Block); 
        }

        public static void SpawnItem(ID id, Vector3 worldPosition, int amount = 1, bool stackOnSpawn = true, Vector3 velocity = default, int despawn = -1)
        {
                SpawnItem(new ItemSlot(id, amount), worldPosition, stackOnSpawn, amount, velocity, despawn);
        }

        /// <summary>Drop <paramref name="slot"/>'s contents as ground items, taking at
        /// most <paramref name="amount"/> and splitting them into full stacks. Returns
        /// the last item spawned, or null when the slot was empty.</summary>
        public static ItemInfo SpawnItem(ItemSlot slot, Vector3 worldPosition, bool stackOnSpawn = true, int amount = 999, Vector3 velocity = default, int despawn = -1)
        {
                int remaining = Mathf.Min(slot.Stack, amount);
                // Items land inside the cell they were dropped in, whatever fractional
                // world position the drop came from.
                Vector3 cell = Vector3Int.FloorToInt(worldPosition);
                ItemInfo spawned = null;
                while (remaining > 0)
                {
                        int stack = Mathf.Min(remaining, slot.Info.StackSize);
                        remaining -= stack;

                        ItemInfo itemInfo = (ItemInfo)CreateInfo(ID.ItemPrefab, cell);
                        itemInfo.item = new ItemSlot();
                        itemInfo.item.Add(slot, stack);
                        itemInfo.Velocity = velocity;
                        itemInfo.despawn = despawn;
                        itemInfo.StackOnSpawn = stackOnSpawn;

                        EntityMachine machine = Acquire(itemInfo);
                        EntityItemLoad.InviteEntity(machine);
                        machine.Initialize(itemInfo);
                        if (Helper.IsHost())
                                ItemSync.BroadcastSpawn(itemInfo);
                        spawned = itemInfo;
                }
                return spawned;
        }

        public static Info Spawn(ID id, Vector3Int worldPosition)
        {
                Entity entity = Dictionary[id];
                Info info = CreateInfo(id, worldPosition);
                EntityMachine machine = Acquire(info);

                if (entity.StaticLoad)
                {
                        EntityStaticLoad.InviteEntity(machine, entity);
                        World.Inst[World.GetChunkCoordinate(worldPosition)].StaticEntity.Add(info);
                }
                else
                        EntityDynamicLoad.InviteEntity(machine);

                machine.Initialize(info);
                if (Helper.IsHost() && entity.StaticLoad)
                        EntitySync.BroadcastEntitySpawn(info);
                if (machine is ISpawnSwing placed)
                        placed.SwingIntoPlace();
                return info;
        } 

        public static EntityMachine SpawnFromInfo(Info info, bool invite = false)
        {
                Entity entity = Dictionary[info.id];
                EntityMachine machine = Acquire(info);

                if (entity.StaticLoad)
                        EntityStaticLoad.InviteEntity(machine, entity);
                else if (invite && info is ItemInfo)
                        EntityItemLoad.InviteEntity(machine);
                else if (invite)
                        EntityDynamicLoad.InviteEntity(machine);

                machine.Initialize(info);
                if (invite && Helper.IsHost() && info is ItemInfo)
                        ItemSync.BroadcastSpawn(info);
                return machine;
        }

        /// <summary>Build (or reuse from the pool) the machine for <paramref name="info"/>
        /// and place it at its spawn position — the one place machines are instantiated.</summary>
        private static EntityMachine Acquire(Info info)
        {
                Entity entity = Dictionary[info.id];
                GameObject gameObject = ObjectPool.GetObject(entity.PrefabName, info.id);
                gameObject.transform.position = info.position;
                return (EntityMachine)
                        (gameObject.GetComponent<EntityMachine>() ?? gameObject.AddComponent(entity.Machine));
        }

        public static Info CreateInfo(ID id, Vector3 worldPosition)
        {
                // Registering only prefab-backed ids means an unregistered id is a loose
                // item: every item shares the item prefab and carries its id in the slot.
                if (!Dictionary.TryGetValue(id, out Entity entity))
                        return CreateItemInfo(id, worldPosition);

                Info info = CreateInfoFrom(entity);
                if (info == null)
                {
                        Debug.LogError("error making info: " + id);
                        return null;
                }
                info.id = id;
                info.position = worldPosition + entity.SpawnOffset;
                return info;
        }

        private static ItemInfo CreateItemInfo(ID itemID, Vector3 worldPosition)
        {
                Entity entity = Dictionary[ID.ItemPrefab];
                ItemInfo info = (ItemInfo)CreateInfoFrom(entity);
                if (info == null)
                {
                        Debug.LogError("error making item info: " + itemID);
                        return null;
                }
                info.id = ID.ItemPrefab;
                info.item = new ItemSlot(itemID);
                info.position = worldPosition + entity.SpawnOffset;
                return info;
        }

        /// <summary>The authored info for an entity: its explicit factory when it shares a
        /// machine type with other ids, otherwise the machine's static CreateInfo().</summary>
        private static Info CreateInfoFrom(Entity entity)
        {
                if (entity.InfoFactory != null) return entity.InfoFactory();

                MethodInfo method = entity.Machine.GetMethod("CreateInfo", BindingFlags.Public | BindingFlags.Static);
                return method != null && method.ReturnType == typeof(Info) ? (Info)method.Invoke(null, null) : null;
        }

}