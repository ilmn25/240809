using System.Collections.Generic;
using UnityEngine;

public enum ItemRarity { Common, Rare, Epic, Legendary }
public enum ItemType { Tool, Armor, Accessory, Block, Structure, Material, Consumable}
public enum ItemGesture { Swing, Thrust, Cast, Shoot} 

public partial class Item
{
    /// <summary>Coins per tier: 40 copper to a silver, 40 silver to a gold, so a full
    /// stack of one tier is exactly one coin of the next. Coin worth is in copper, and
    /// everything coin-related (prices, payouts, quota) is derived from these. Coins carry
    /// that trade as their craft recipe, so the money changer's exchange (and any craft UI)
    /// turns a full stack of a tier into one coin of the tier above.</summary>
    public const int CoinsPerTier = 40;
    public const int CopperWorth = 1;
    public const int SilverWorth = CoinsPerTier * CopperWorth;
    public const int GoldWorth = CoinsPerTier * SilverWorth;

    public static void Initialize()
    {
        Loot loot;
  
        // Blocks
        AddBlockDefinition(ID.BrickBlock, 8, 1, SfxID.HitMetal, description: "A heavy brick block used for durable structures.", materials: new Dictionary<ID, int> { { ID.Gravel, 3 }, { ID.Slag, 1 } });
        loot = new (ID.BrickBlock);
        loot.Add(1, 3, ID.Gravel);
        loot.Add(0.5f, 1, ID.Brick);
        loot.Add(0.5f, 1, ID.Slag);
        loot.AddRare(0.06f, 1, ID.Geode);
        AddBlockDefinition(ID.MarbleBlock, 10, 1, SfxID.HitMetal, description: "Polished marble block with a pristine look.", materials: new Dictionary<ID, int> { { ID.Gravel, 1 }, { ID.Brick, 1 } }, craftStack: 2);
        loot = new (ID.MarbleBlock);
        loot.Add(1, 2, ID.Gravel);
        loot.Add(0.5f, 1, ID.Gravel);
        loot.Add(0.4f, 1, ID.Flint);
        loot.AddRare(0.08f, 1, ID.Fossil);
        AddBlockDefinition(ID.GrassBlock, 4, 1, SfxID.HitStone, description: "Basic dirt block, useful for filling and farming.", worth: 2);
        loot = new (ID.GrassBlock);
        loot.Add(1, 3, ID.Mud);
        loot.Add(0.5f, 1, ID.Flint);
        loot.Add(0.5f, 1, ID.Sticks);
        AddBlockDefinition(ID.SandBlock, 3, 1, SfxID.HitSand, description: "Fine sand block used for glassmaking and terrain.", materials: new Dictionary<ID, int> { { ID.Sand, 1 } }, craftStack: 2);
        loot = new (ID.SandBlock);
        loot.Add(1, 3, ID.Sand);
        loot.Add(0.5f, 1, ID.Sand);
        AddBlockDefinition(ID.BackroomBlock, 12, 2, SfxID.HitStone, description: "Mysterious block from the backroom; fragile to danger.");
        loot = new (ID.BackroomBlock);
        loot.Add(1, 2, ID.Gravel);
        loot.Add(0.5f, 1, ID.Mud);
        loot.AddRare(0.1f, 1, ID.Fossil);
        AddBlockDefinition(ID.StoneBlock, 6, 1, SfxID.HitStone, description: "Common stone block, the foundation of many builds.", worth: 2);
        loot = new (ID.StoneBlock);
        loot.Add(1, 3, ID.Gravel);
        loot.Add(0.5f, 1, ID.LeadChunks);
        loot.Add(0.5f, 1, ID.LeadChunks);
        loot.Add(0.5f, 1, ID.LeadChunks);
        loot.AddRare(0.05f, 1, ID.Geode);
        AddBlockDefinition(ID.WoodBlock, 6, 2, SfxID.HitStone, description: "Wood block from trees; a basic construction material.", burnResult: ID.Charcoal, worth: 4);
        AddBlockDefinition(ID.GraniteBlock, 9, 2, SfxID.HitStone, description: "Hard granite block, tough and reliable.");
        loot = new (ID.GraniteBlock);
        loot.Add(1, 2, ID.Gravel);
        loot.Add(0.5f, 1, ID.Flint);
        loot.Add(0.4f, 1, ID.IronChunks);
        loot.AddRare(0.08f, 1, ID.Geode);
        AddBlockDefinition(ID.PlatformBlock, 1000000, 1000000, SfxID.HitMetal, description: "The unbreakable hull plating of the diving-bell ship.");
        // Internal mining-box entity — placed by mining tools, never crafted by the player.
        AddBlockDefinition(ID.MiningBox, description: "Marks a block to be mined by the crew. Pick it at a construction station and click a block to designate it, or click a placed marker to cancel and repair the block.");
        AddBlockDefinition(ID.OverlayBlock);
        // Materials
        AddMaterialDefinition(ID.Bullet, "High-explosive bullet rounds for guns.", materials: new Dictionary<ID, int> { { ID.Gunpowder, 1 }, { ID.Casing, 1 }}, craftStack: 5, time:1500);
        AddMaterialDefinition(ID.Arrow, "A wooden shaft with a flint head. Ammunition for every bow.", materials: new Dictionary<ID, int> { { ID.Sticks, 1 }, { ID.Flint, 1 } }, craftStack: 6, stackSize: 80, worth: 1);
        AddMaterialDefinition(ID.Casing, "Empty shell casing for ammunition.", materials: new Dictionary<ID, int> { { ID.Lead, 2 }, { ID.Steel, 1 } });
        AddMaterialDefinition(ID.Sulphur, "Powdered explosive component.", materials: new Dictionary<ID, int> { { ID.Brick, 3 }, { ID.Charcoal, 1 } });
        AddMaterialDefinition(ID.Gunpowder, "A volatile black powder of charcoal and sulphur. Pours the fire into bullets and landmines.", materials: new Dictionary<ID, int> { { ID.Charcoal, 1 }, { ID.Sulphur, 1 } }, craftStack: 4, time: 1000);
        AddMaterialDefinition(ID.IncendiaryBullet, "Incendiary bullet rounds that set targets on fire.", materials: new Dictionary<ID, int> { { ID.Gunpowder, 1 }, { ID.Cytoplasm, 1 }, { ID.Casing, 1 } }, craftStack: 5, time: 1500);
        AddMaterialDefinition(ID.ShotgunRound, "Fat shotgun shells packed with powder and shot. Only a shotgun can fire them.", materials: new Dictionary<ID, int> { { ID.Gunpowder, 2 }, { ID.Casing, 1 }, { ID.Steel, 1 } }, craftStack: 4, time: 1500);
        AddConsumableDefinition(ID.Foul, 3, "Fresh poultry meat from wild fowl.");
        AddConsumableDefinition(ID.Meat, 4, "Raw meat, can be cooked for better healing.", worth: 3);
        AddConsumableDefinition(ID.CookedMeat, 10, "A hearty grilled steak, far better than a skewer.", materials: new Dictionary<ID, int> { { ID.Meat, 1 } }, time:2000);
        AddConsumableDefinition(ID.CookedChicken, 10, "A hearty grilled chicken, far better than a skewer.", materials: new Dictionary<ID, int> { { ID.Foul, 1 } }, time:2000);
        AddConsumableDefinition(ID.MeatSkewer, 6, "Chunks of meat roasted on a stick over a campfire.", materials: new Dictionary<ID, int> { { ID.Meat, 1 }, { ID.Sticks, 1 } }, time: 1500, worth: 4);
        AddConsumableDefinition(ID.VeggieSkewer, 5, "Corn and pumpkin roasted on a stick over a campfire.", materials: new Dictionary<ID, int> { { ID.Corn, 1 }, { ID.Pumpkin, 1 }, { ID.Sticks, 1 } }, time: 1500, worth: 4);
        AddConsumableDefinition(ID.MixedSkewer, 7, "Meat and corn roasted together on a stick over a campfire.", materials: new Dictionary<ID, int> { { ID.Meat, 1 }, { ID.Corn, 1 }, { ID.Sticks, 1 } }, time: 1500, worth: 5);
        AddConsumableDefinition(ID.ChickenSkewer, 6, "Pieces of chicken roasted on a stick over a campfire.", materials: new Dictionary<ID, int> { { ID.Foul, 1 }, { ID.Sticks, 1 } }, time: 1500, worth: 4);
        AddConsumableDefinition(ID.Corn, 4, "A fresh ear of corn, hearty and filling.", stackSize: 40, worth: 3);
        AddConsumableDefinition(ID.Pumpkin, 5, "A plump pumpkin, substantial and filling.", stackSize: 20, worth: 3);
        AddConsumableDefinition(ID.CookedEgg, 5, "A cooked egg, warm and filling.", materials: new Dictionary<ID, int> { { ID.Egg, 1 } }, time: 2000, stackSize: 40);
        AddConsumableDefinition(ID.CookedBerries, 4, "Warm cooked berries, sweet and filling.", stackSize: 40);
        AddConsumableDefinition(ID.CookedCorn, 7, "A roasted ear of corn, hearty and filling.", stackSize: 40);
        AddConsumableDefinition(ID.CookedPumpkin, 8, "A baked pumpkin, warm and filling.", stackSize: 20);
        AddConsumableDefinition(ID.StarBun, 10, "A star-shaped bun from the surface, sweet and filling.", stackSize: 40);
        AddConsumableDefinition(ID.AbyssDelicacy, 14, "A layered delicacy of deep-abyss ingredients, deeply filling.", stackSize: 20);
        AddConsumableDefinition(ID.CrimsonSoup, 12, "A rich crimson soup, warming and restorative.", stackSize: 20);
        AddConsumableDefinition(ID.Berries, 2, "A small handful of wild berries, edible for a little hunger.", stackSize: 40, worth: 2);
        AddConsumableDefinition(ID.CookedDeathcap, 0, "A cooked mushroom that restores health.", materials: new Dictionary<ID, int> { { ID.Deathcap, 1 } }, time: 2000, healValue: 12);
        AddConsumableDefinition(ID.Bandages, 0, "Clean bandages that patch up wounds.", materials: new Dictionary<ID, int> { { ID.Fabric, 1 } }, healValue: 12);
        Item heart = Make(ID.Heart, ItemType.Consumable, "A still-warm heart that mends wounds when picked up.", 1);
        heart.HealValue = 8;
        heart.HealOnPickup = true;
        heart.DespawnTime = 20f;
        Register(heart);
        AddMaterialDefinition(ID.Sand, "Loose sand collected from desert debris and deposits.", worth: 2);
        AddMaterialDefinition(ID.Glass, "Smelted glass used for windows and light fixtures.", materials: new Dictionary<ID, int> { { ID.Sand, 2 } }, time: 1800);
        AddMaterialDefinition(ID.Shell, "A tiny collection of shells found on the ground.", worth: 3);
        AddMaterialDefinition(ID.Mud, "Wet earth used for mulch and ground work.", worth: 2);
        AddMaterialDefinition(ID.Gravel, "Loose gravel chunks for crafting and building.", worth: 2);
        AddMaterialDefinition(ID.Sticks, "A small bundle of sticks for tools and torches.", burnResult: ID.Charcoal, worth: 2);
        AddMaterialDefinition(ID.Cytoplasm, "Strange viscous substance from creatures.", worth: 4);
        AddMaterialDefinition(ID.SpiderWeb, "Sticky silk woven by spiders.", worth: 2);
        AddMaterialDefinition(ID.Silk, "Fine spider silk, spun into thread.", worth: 3);
        AddMaterialDefinition(ID.BloodRed, "A pool of blood left behind by a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.BloodBlack, "A pool of black blood left behind by a creature of the dark.", pickupable: false);
        AddMaterialDefinition(ID.Sweat, "A damp bead of sweat.", pickupable: false, despawnTime: 10f);
        AddMaterialDefinition(ID.OrganIntestines, "Slick intestines spilled from a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.OrganStomach, "A torn stomach left behind by a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.OrganSkull, "A cracked skull knocked loose from a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.OrganLimb, "A severed limb torn from a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.OrganRibcage, "A shattered ribcage torn open by a wound.", pickupable: false);
        AddMaterialDefinition(ID.OrganBrain, "A pulpy brain spilling from a cracked skull.", pickupable: false);
        AddMaterialDefinition(ID.OrganBone, "A splintered bone torn from a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.OrganTeeth, "A scatter of teeth knocked out by a blow.", pickupable: false);
        AddMaterialDefinition(ID.OrganLiver, "A dark liver gouged from a wounded creature.", pickupable: false);
        AddMaterialDefinition(ID.Acorn, "A tiny seed, useful for planting or crafting.", worth: 2);
        AddMaterialDefinition(ID.CornSeed, "A kernel of dried corn, ready to plant.", materials: new Dictionary<ID, int> { { ID.Corn, 1 } }, craftStack: 2);
        AddMaterialDefinition(ID.PumpkinSeed, "A seed saved from a pumpkin, ready to plant.", materials: new Dictionary<ID, int> { { ID.Pumpkin, 1 } }, craftStack: 2);
        AddMaterialDefinition(ID.Paper, "Thin paper used for notes or blueprints.", materials: new Dictionary<ID, int> { { ID.Plank, 1 }, { ID.Charcoal, 1 } }, burnResult: ID.Charcoal);
        AddMaterialDefinition(ID.Wool, "Soft wool, used for cloth and insulation.", burnResult: ID.Charcoal, worth: 5);
        AddMaterialDefinition(ID.Fabric, "Woven fabric, ideal for wearable gear.", materials: new Dictionary<ID, int> { { ID.Wool, 2 } }, time:1500, burnResult: ID.Charcoal);
        AddMaterialDefinition(ID.Flint, "Sharp stone shards for toolmaking.", worth: 3);
        AddMaterialDefinition(ID.IronChunks, "Chunks of metal for smelting.", worth: 6);
        AddMaterialDefinition(ID.Meteorite, "Rare meteoric ore from a fallen meteor.", worth: 8);
        AddMaterialDefinition(ID.LeadChunks, "Chunks of lead ore for smelting.", worth: 5);
        AddMaterialDefinition(ID.Lead, "Strong forged lead for crafting and building.", materials: new Dictionary<ID, int> { { ID.LeadChunks, 1 }, { ID.Charcoal, 1 } }, time:2000);
        AddMaterialDefinition(ID.Copper, "A minted copper coin, the smallest denomination.", stackSize: CoinsPerTier, worth: CopperWorth);
        AddMaterialDefinition(ID.Charcoal, "Burned wood fuel for smelting.", materials: new Dictionary<ID, int> { { ID.Wood, 1 } }, time:1000);
        AddMaterialDefinition(ID.Steel, "Strong forged metal for high-tier items.", materials: new Dictionary<ID, int> { { ID.IronChunks, 3 }, {ID.Charcoal, 1} }, time:2000);
        AddMaterialDefinition(ID.Slag, "Crusty residue left behind when ore is smelted. Pressed into brick blocks.", worth: 4);
        AddMaterialDefinition(ID.Stake, "Wooden stake for defense and traps.", materials: new Dictionary<ID, int> { { ID.Wood, 2 } }, burnResult: ID.Charcoal, time:1000);
        AddMaterialDefinition(ID.Brick, "A rough brick of smelted residue, used in construction and crafting.", materials: new Dictionary<ID, int> { { ID.Gravel, 2 }, {ID.Charcoal, 1} }, time:1500);
        AddMaterialDefinition(ID.Wood, "A solid tree log, base for many constructions.", burnResult: ID.Charcoal, worth: 4);
        AddMaterialDefinition(ID.MourningWood, "Eerie wood harvested from a tree mimic.", burnResult: ID.Charcoal, worth: 6);
        AddMaterialDefinition(ID.Plank, "Wooden plank crafted from logs.", materials: new Dictionary<ID, int> { { ID.Wood, 3 } }, time:1000, burnResult: ID.Charcoal);
        AddConsumableDefinition(ID.Deathcap, 2, "A rare poisonous mushroom. Eating it raw hurts.", damageValue: 4, worth: 4);
        AddConsumableDefinition(ID.OysterShrooms, 3, "A cluster of oyster mushrooms, tender and savoury.", worth: 4);
        AddConsumableDefinition(ID.Toadstool, 2, "A spotted toadstool. Eating it raw hurts.", damageValue: 4, worth: 4);
        AddMaterialDefinition(ID.Orchids, "A delicate wild orchid that grows in grassy meadows.", worth: 2);
        AddMaterialDefinition(ID.Cotton, "Fluffy cotton bolls, spun into thread and cloth.", burnResult: ID.Ash, worth: 3);
        AddMaterialDefinition(ID.Tulips, "A bright tulips that blooms in sunny meadows.", worth: 2);
        AddMaterialDefinition(ID.Daisies, "A cheerful cluster of daisies growing in the grass.", worth: 2);
        AddMaterialDefinition(ID.Ash, "Fine grey ash left behind by fire.", worth: 2);
        AddMaterialDefinition(ID.BirdShit, "A lump of bird droppings dropped by a pigeon.", stackSize: 30, worth: 1);
        AddMaterialDefinition(ID.Geode, "A dense rock waiting to be cracked open. Crush it in a pulverizer.", worth: 15);
        AddMaterialDefinition(ID.Fossil, "A fossilized remnant shaken loose from a crushed geode.", worth: 20);
        AddMaterialDefinition(ID.Gold, "A gleaming gold coin, the largest denomination.", materials: new Dictionary<ID, int> { { ID.Silver, CoinsPerTier } }, stackSize: CoinsPerTier, worth: GoldWorth);
        AddMaterialDefinition(ID.Silver, "A polished silver coin, worth forty copper.", materials: new Dictionary<ID, int> { { ID.Copper, CoinsPerTier } }, stackSize: CoinsPerTier, worth: SilverWorth);
        AddMaterialDefinition(ID.PetrifiedDelver, "The calcified or crystallized remains of an explorer from a bygone era. Their body has fused with the environment, and the relic is lodged in their chest or hands like a heart.", worth: 3 * GoldWorth);
        AddConsumableDefinition(ID.CradleOfBlood, 0, "A dark cradle brimming with vital blood. Consuming it permanently increases your max health.", stackSize: 10, maxHpBonus: 4, worth: 5 * GoldWorth);
        AddRelicDefinition(ID.StarCompass, "A relic of the Abyss that always points the way to the deepest treasures, no matter how far the descent.", ItemRarity.Epic, worth: 8 * GoldWorth);
        AddRelicDefinition(ID.UnheardBell, "A relic of the Abyss that rings only in silence, its tone said to reveal what lies hidden in the dark.", ItemRarity.Epic, worth: 8 * GoldWorth);
        AddRelicDefinition(ID.BlazeReap, "A relic of the Abyss that draws the fire of the deep, ready to rain destruction from on high.", ItemRarity.Legendary, worth: 15 * GoldWorth);
        AddRelicDefinition(ID.ThousandMenWedge, "A relic of the Abyss, a vast spike driven into the stone where countless Delvers once gathered.", ItemRarity.Rare, worth: 5 * GoldWorth);
        AddRelicDefinition(ID.SunSphere, "A relic of the Abyss that holds a sliver of the sun, faintly warm to the touch.", ItemRarity.Epic, worth: 10 * GoldWorth);
        AddConsumableDefinition(ID.HornOfPlenty, 0, "An ever-brimming horn of abundance. Consuming it permanently increases your max hunger.", stackSize: 10, maxHungerBonus: 4, worth: 5 * GoldWorth);
        AddConsumableDefinition(ID.Everlung, 0, "A deep-abyss lung that never fills. Consuming it permanently increases your max stamina.", stackSize: 10, maxStaminaBonus: 10f, worth: 5 * GoldWorth);
        AddConsumableDefinition(ID.Windstep, 0, "A feather that hums with wind. Consuming it permanently increases your move speed.", stackSize: 10, moveSpeedBonus: 0.03f, worth: 5 * GoldWorth);
        AddConsumableDefinition(ID.SecondWind, 0, "A bottled breath of the deep. Consuming it permanently increases your stamina regeneration.", stackSize: 10, staminaRegenBonus: 1f, worth: 5 * GoldWorth);

        // Structures
        AddStructureDefinition(ID.Chest, new Dictionary<ID, int> { { ID.Wood, 10 } }, 100, description: "A storage chest for keeping loot safe.");
        AddStructureDefinition(ID.Desk, new Dictionary<ID, int> { { ID.Sticks, 2 }, { ID.Flint, 2 }, { ID.Wood, 5 } }, 100, description: "A workbench to build other machines.");
        AddStructureDefinition(ID.Smelter, new Dictionary<ID, int> { { ID.Wood, 8 }, { ID.Gravel, 6 } }, 100, description: "A dedicated smelter used to turn sand into glass.");
        AddStructureDefinition(ID.MasonryWorkbench, new Dictionary<ID, int> { { ID.Wood, 10 }, { ID.Gravel, 8 } }, 100, description: "A masonry bench for building advanced stonework and powering anvils.");
        AddStructureDefinition(ID.Workbench, new Dictionary<ID, int> { { ID.Lead, 5 }, { ID.Brick, 3 } , { ID.Stake, 3 } }, 100, description: "Crafts basic tools like spear, pickaxe and sledgehammer.");
        AddStructureDefinition(ID.CarpenterWorkbench, new Dictionary<ID, int> { { ID.Wood, 10 }, { ID.Plank, 5 } }, 100, description: "Crafts beds, looms and signs.");
        AddStructureDefinition(ID.Loom, new Dictionary<ID, int> { { ID.Plank, 6 }, { ID.Sticks, 2 } }, 100, description: "Weaves wool into fabric.");
        AddStructureDefinition(ID.Bed, new Dictionary<ID, int> { { ID.Fabric, 3 }, { ID.Plank, 3 } }, 100, description: "A place to sleep through the night.", burnResult: ID.Charcoal);
        AddStructureDefinition(ID.Sign, new Dictionary<ID, int> { { ID.Plank, 2 }, { ID.Sticks, 2 } }, 100, description: "A wooden sign for labels and notes.", burnResult: ID.Charcoal);
        AddBlockDefinition(ID.MulchBlock, 4, 1, SfxID.HitStone, description: "A soft ground block made from mud.", materials: new Dictionary<ID, int> { { ID.Mud, 1 } });
        AddBlockDefinition(ID.ForestBlock, 4, 1, SfxID.HitStone, description: "Rich forest soil, home to dense woodland.", worth: 4);
        loot = new (ID.ForestBlock);
        loot.Add(1, 3, ID.Mud);
        loot.Add(0.5f, 1, ID.Flint);
        loot.Add(0.5f, 1, ID.Sticks);
        AddStructureDefinition(ID.Stonecutter, new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Brick, 3 }, { ID.Plank, 3 }}, 100, description: "Cuts stone into bricks and brick blocks quickly.");
        AddStructureDefinition(ID.Sawmill, new Dictionary<ID, int> { { ID.Lead, 1 }, { ID.Brick, 3 }, { ID.Wood, 5 }}, 100, description: "Transforms logs into planks and stakes for building.");
        AddStructureDefinition(ID.Campfire, new Dictionary<ID, int> { { ID.Gravel, 4 }, { ID.Flint, 1 }, { ID.Wood, 5 }}, 100, description: "Cooks skewers and creates charcoal while giving light.");
        AddStructureDefinition(ID.Grill, new Dictionary<ID, int> { { ID.Gravel, 6 }, { ID.Lead, 2 }, { ID.Sticks, 3 } }, 150, description: "A stone-and-iron grill. Cooks hearty steaks that a campfire cannot.");
        AddStructureDefinition(ID.Furnace, new Dictionary<ID, int> { { ID.Wood, 3 }, { ID.Gravel, 3 } , { ID.Charcoal, 3 } }, 100, description: "Smelts ore into metal and fires brick from gravel and charcoal.");
        AddStructureDefinition(ID.Anvil, new Dictionary<ID, int> { { ID.Steel, 4 }, { ID.Sledgehammer, 1}}, 100, description: "Forges steel weapons and tools at higher quality.");
        AddStructureDefinition(ID.BlueprintStation, new Dictionary<ID, int> { { ID.Stake, 6 }, { ID.Flint, 2 } }, 100, description: "Unlocks blueprint-based crafting options.");
        AddStructureDefinition(ID.FieldStation, new Dictionary<ID, int> { { ID.Wood, 8 }, { ID.Sticks, 4 } }, 100, description: "A lightweight station specialized for field planting tools.");
        AddStructureDefinition(ID.ConstructionStation, new Dictionary<ID, int> { { ID.Wood, 8 }, { ID.Sticks, 4 }, { ID.Gravel, 2 } }, 150, description: "Marks a construction zone. Blocks and mining only work within its range.");
        AddStructureDefinition(ID.ImprovisedPlanter, new Dictionary<ID, int> { { ID.Wood, 3 }, { ID.Sticks, 2 } }, 100, description: "A basic planter. Plant any seed in it to grow a crop.");
        AddStructureDefinition(ID.CrockPot, new Dictionary<ID, int> { { ID.Steel, 3 }, { ID.Gravel, 4 }, { ID.Sticks, 2 } }, 150, description: "A crock pot that cooks food. Add raw ingredients and it cooks them.");
        AddStructureDefinition(ID.Lamp, new Dictionary<ID, int> {{ ID.Stake, 2 }, { ID.Cytoplasm, 2 }}, 100, description: "A placeable lamp. Right-click to toggle the light on and off.", furniture: true);
        AddStructureDefinition(ID.TorchStand, new Dictionary<ID, int> { { ID.Sticks, 3 }, { ID.Wood, 2 } }, 100, description: "A wooden stand that holds a torch. Right-click with a lit torch to place it.", furniture: true);
        AddStructureDefinition(ID.Generator, new Dictionary<ID, int> { { ID.Steel, 4 }, { ID.Lead, 3 }, { ID.Glass, 2 } }, 200, description: "Powers structures within a 9-block radius.");
        AddStructureDefinition(ID.OwlStatue, new Dictionary<ID, int> { { ID.Gravel, 6 } }, 100, description: "A stone owl statue that serves as the Guide's home — right-click to offer flowers for a permanent upgrade.");
        AddStructureDefinition(ID.DivingBell, null, 500, furniture: true, description: "The diving bell at the centre of the dive. Deposit coins and valuables to fill the quota before it surfaces.");
        AddStructureDefinition(ID.Terminal, null, 500, furniture: true, description: "The ship's terminal. Surface the bell and bank its cargo before the dark comes.");
        AddStructureDefinition(ID.ChickenNest, new Dictionary<ID, int> { { ID.Wood, 4 }, { ID.Sticks, 4 } }, 100, description: "A nest where chickens roost. Keeps a rooster, hens and a chick around it.");
        AddStructureDefinition(ID.BulletinBoard, null, 100, furniture: true, description: "A wooden bulletin board that serves as the Questmaster's home — the quest-giver lives and respawns here.");
        AddStructureDefinition(ID.MercenaryTent, null, 100, description: "A canvas tent at the outpost where a mercenary can be hired.");
        AddStructureDefinition(ID.OldRadio, null, 100, furniture: true, description: "An old radio — one of the key items a travelling merchant looks for. Found in chests.");
        AddStructureDefinition(ID.Scarecrow, new Dictionary<ID, int> { { ID.Plank, 3 }, { ID.Stake, 2 } }, 100, furniture: true, description: "A scarecrow that keeps pigeons away from the surrounding area.");
        AddStructureDefinition(ID.DriedWell, new Dictionary<ID, int> { { ID.Gravel, 6 }, { ID.Plank, 2 } }, 100, furniture: true, description: "A dried-up stone well, long since gone dry.");
        AddStructureDefinition(ID.Chair, new Dictionary<ID, int> { { ID.Plank, 2 } }, 100, furniture: true, description: "A simple wooden chair.");
        AddStructureDefinition(ID.Bookshelf, new Dictionary<ID, int> { { ID.Plank, 4 }, { ID.Paper, 2 } }, 100, furniture: true, description: "A sturdy wooden bookshelf for storing tomes.");
        AddStructureDefinition(ID.Shelf, new Dictionary<ID, int> { { ID.Wood, 2 } }, 100, description: "A small wooden shelf that holds four stacks of items.");
        AddStructureDefinition(ID.ToolRack, new Dictionary<ID, int> { { ID.Wood, 3 }, { ID.Sticks, 4 } }, 100, description: "A rack for spare tools and weapons. Allies take what they need and stash the rest here.");
        AddStructureDefinition(ID.WoodenCrate, new Dictionary<ID, int> { { ID.Plank, 3 }, { ID.Sticks, 4 } }, 100, description: "A wooden crate that holds a stack of stored items.");
        AddStructureDefinition(ID.Carriage, new Dictionary<ID, int> { { ID.Plank, 12 }, { ID.Lead, 2 }, { ID.Stake, 2 } }, 200, description: "A sturdy wagon the party stores loot in. Hitch pets to it to haul it along.");
        AddStructureDefinition(ID.Door, new Dictionary<ID, int> { { ID.Plank, 3 } }, 100, description: "A wooden door. Right-click to open or close it.");
        AddStructureDefinition(ID.DungeonDoor, null, 200, furniture: true, description: "A heavy brick door that descends into the dungeon depths.");
        AddStructureDefinition(ID.Threshold, null, 200, furniture: true, description: "A shimmering threshold portal. Right-click to step back out into the Abyss.");
        AddStructureDefinition(ID.Pond, new Dictionary<ID, int> { { ID.Gravel, 4 }, { ID.Sand, 2 } }, 100, description: "A shallow pond of fresh water. Swing an empty bucket at it to fill it.");
        AddStructureDefinition(ID.Sprinkler, new Dictionary<ID, int> { { ID.Lead, 2 }, { ID.Steel, 2 }, { ID.Gravel, 3 } }, 100, description: "Automatically waters nearby planters.");
        AddStructureDefinition(ID.OldPot, null, 100, description: "A fragile old pot. Smash it for a surprise.");
        AddStructureDefinition(ID.FallenTree, null, 100, description: "A fallen tree lying in the woods. Chop it up for timber.");
        AddStructureDefinition(ID.MudPile, null, 100, description: "A mound of wet earth. Dig it out for mud.");
        AddStructureDefinition(ID.OilBarrel, new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Plank, 3 }, { ID.Brick, 2 } }, 150, description: "A barrel of oil. It explodes when it catches fire. Swing an empty bucket at it to collect the oil.");
        AddStructureDefinition(ID.Barrel, new Dictionary<ID, int> { { ID.Plank, 4 }, { ID.Steel, 1 } }, 100, description: "A plain wooden barrel. Fill it with a liquid to store it, or swing an empty bucket at a filled barrel to collect its contents.");
        AddStructureDefinition(ID.WoodSpikeTrap, new Dictionary<ID, int> { { ID.Stake, 4 }, { ID.Plank, 2 } }, 60, description: "A crude board of sharpened stakes. Enemies that step on it get hurt.", burnResult: ID.Charcoal);
        AddStructureDefinition(ID.MetalSpikeTrap, new Dictionary<ID, int> { { ID.Stake, 6 }, { ID.Steel, 2 } }, 100, description: "A sturdier iron-spiked trap that hits enemies much harder than wood.");
        AddStructureDefinition(ID.Landmine, new Dictionary<ID, int> { { ID.Gunpowder, 2 }, { ID.Steel, 2 }, { ID.Casing, 1 } }, 80, description: "A pressure-plate mine. Step on it and it detonates in a violent blast.");
        AddStructureDefinition(ID.LightningRod, new Dictionary<ID, int> { { ID.Lead, 3 }, { ID.Steel, 2 }, { ID.Stake, 2 } }, 100, description: "Attracts lightning during storms, protecting the surrounding area.");
        AddStructureDefinition(ID.Pulverizer, new Dictionary<ID, int> { { ID.Gravel, 10 }, { ID.Steel, 4 } }, 200, description: "Crushes geodes into ores and fossils.");
        AddStructureDefinition(ID.Refinery, new Dictionary<ID, int> { { ID.Gravel, 12 }, { ID.Steel, 6 }, { ID.Glass, 2 } }, 200, description: "Melts valuable items down into coin.");

        // Armor grants its stats just by being carried; each blocked hit wears it down.
        AddArmorDefinition(ID.Beanie, 0, 0f, 8,
            "A knitted cotton beanie. Keeps the cold off in snow.",
            materials: new Dictionary<ID, int> { { ID.Cotton, 3 } }, time: 600,
            warmth: 0.5f);
        AddArmorDefinition(ID.WoodenBracers, 0, 0f, 10,
            "Wooden arm guards. Their light weight quickens the swing.",
            materials: new Dictionary<ID, int> { { ID.Plank, 2 }, { ID.Sticks, 2 } }, time: 700,
            swingSpeedBonus: 0.1f);
        AddArmorDefinition(ID.WoodenBoots, 0, 0.04f, 10,
            "Wooden-soled boots. Keep the feet light enough to slip a blow.",
            materials: new Dictionary<ID, int> { { ID.Plank, 2 }, { ID.Sticks, 1 } }, time: 700);
        AddArmorDefinition(ID.WoodenShield, 1, 0f, 15,
            "A slatted wooden shield. Blocks hits with its guard heart and steadies the arm.",
            materials: new Dictionary<ID, int> { { ID.Wood, 4 }, { ID.Sticks, 2 } }, time: 1500,
            staminaBonus: 20);
        AddArmorDefinition(ID.FurHat, 0, 0f, 20,
            "A thick fur hat of layered wool. Full protection against the cold.",
            materials: new Dictionary<ID, int> { { ID.Wool, 3 }, { ID.Fabric, 1 } }, time: 2000, rarity: ItemRarity.Rare,
            warmth: 1f);
        AddArmorDefinition(ID.SteelBracers, 0, 0f, 25,
            "Articulated steel bracers. Their balance makes every swing faster.",
            materials: new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Fabric, 1 } }, time: 2000, rarity: ItemRarity.Rare,
            swingSpeedBonus: 0.2f);
        AddArmorDefinition(ID.SteelBoots, 0, 0.08f, 25,
            "Articulated steel boots. Heavy, but they turn a blow aside.",
            materials: new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Fabric, 1 } }, time: 2000, rarity: ItemRarity.Rare);
        AddArmorDefinition(ID.SteelShield, 2, 0f, 30,
            "A broad steel shield. Two guard hearts and a deep reserve of stamina.",
            materials: new Dictionary<ID, int> { { ID.Steel, 3 }, { ID.Plank, 2 } }, time: 2500, rarity: ItemRarity.Rare,
            staminaBonus: 40);

        AddBackpackDefinition(ID.Backpack, 9,
            "A cotton pack worn on the back. Carries nine extra stacks.",
            materials: new Dictionary<ID, int> { { ID.Cotton, 4 } }, time: 800);
        AddBackpackDefinition(ID.LargeBackpack, 18,
            "A reinforced wool pack. Carries eighteen extra stacks.",
            materials: new Dictionary<ID, int> { { ID.Wool, 3 }, { ID.Fabric, 3 } }, time: 1800, rarity: ItemRarity.Rare);

        // Tools with bespoke projectile behaviour are written out by hand below the table.
        foreach (ToolSpec spec in ToolSpecs)
            AddToolDefinition(spec);

        AddToolDefinition(
            id: ID.Egg,
            gesture: ItemGesture.Shoot,
            speed: 1f,
            range: 1,
            projectileInfo: new EggProjectileInfo {
                Sprite = ID.Egg,
                Damage = 2,
                Knockback = 6,
                CritChance = 5,
                Spread = 1.5f,
                LifeSpan = 10000,
                Speed = 20,
                Gravity = -22f,
                Radius = 0.2f,
                Ammo = ID.Egg,
            },
            stackSize: 40,
            durability: -1,
            projectileOffset: 1f,
            description: "A fresh egg laid by a hen. Throw it at something and it splats for a little damage.",
            worth: 3,
            holdoutOffset: new Vector2(0.65f, 0)
        );

        AddToolDefinition(
            id: ID.Torch,
            gesture: ItemGesture.Swing,
            speed: 1.2f,
            range: 1,
            projectileInfo: new TorchProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 2,
                Radius = 2,
            },
            durability: 120,
            description: "A burning torch that sets flammable objects alight.",
            materials: new Dictionary<ID, int> { { ID.Sticks, 1 }, { ID.Cytoplasm, 1 } },
            holdoutOffset: new Vector2(0.65f, 0),
            glow: true
        );

        AddToolDefinition(
            id: ID.Bucket,
            gesture: ItemGesture.Swing,
            sfx: SfxID.HitMetal,
            speed: 1.6f,
            range: 1,
            projectileInfo: new SwingProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 4,
                Radius = 2,
                Breaking = 0,
                OperationType = OperationType.None
            },
            durability: -1,
            description: "An empty bucket. Swing it at a pond to fill it.",
            materials: new Dictionary<ID, int> { { ID.Steel, 2 } },
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.BucketOfWater,
            gesture: ItemGesture.Swing,
            sfx: SfxID.HitMetal,
            speed: 1.6f,
            range: 1,
            projectileInfo: new WaterSplashProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 4,
                Radius = 3,
                Breaking = 0,
                OperationType = OperationType.None
            },
            durability: -1,
            description: "A bucket of fresh water. Swing it to water all nearby planters.",
            holdoutOffset: new Vector2(0.5f, 0)
        );
        AddToolDefinition(
            id: ID.BucketOfLava,
            gesture: ItemGesture.Swing,
            sfx: SfxID.HitMetal,
            speed: 1.6f,
            range: 1,
            projectileInfo: new SwingProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 4,
                Radius = 2,
                Breaking = 0,
                OperationType = OperationType.None
            },
            durability: -1,
            description: "A bucket filled with molten lava.",
            holdoutOffset: new Vector2(0.5f, 0)
        );
        AddToolDefinition(
            id: ID.BucketOfHoney,
            gesture: ItemGesture.Swing,
            sfx: SfxID.HitMetal,
            speed: 1.6f,
            range: 1,
            projectileInfo: new SwingProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 4,
                Radius = 2,
                Breaking = 0,
                OperationType = OperationType.None
            },
            durability: -1,
            description: "A bucket filled with honey.",
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.BucketOfOil,
            gesture: ItemGesture.Swing,
            sfx: SfxID.HitMetal,
            speed: 1.6f,
            range: 1,
            projectileInfo: new SwingProjectileInfo {
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Speed = 4,
                Radius = 2,
                Breaking = 0,
                OperationType = OperationType.None
            },
            durability: -1,
            description: "A bucket filled with oil. Collected from an oil barrel.",
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.Grenade,
            gesture: ItemGesture.Shoot,
            speed: 1.1f,
            sfx: SfxID.Pistol,
            projectileInfo: new GrenadeProjectileInfo {
                Sprite = ID.Grenade,
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Spread = 2f, Recoil = 8f,
                LifeSpan = 132,
                Speed = 16,
                Gravity = -24f,
                Radius = 0.3f,
                FuseAfterLanding = 1.5f,
                Ammo = ID.Grenade,
                Blast = new ExplosionProjectileInfo {
                    Damage = 24,
                    Knockback = 12,
                    Radius = 3f,
                    Sprite = ID.BulletProjectile,
                    Class = ProjectileClass.Magic,
                    SkipSource = true, // spares the thrower
                    SpawnFireParticles = false,
                },
            },
            description: "A throwable explosive. It arcs, rests for a moment, then detonates in a blast — spares the thrower.",
            materials: new Dictionary<ID, int> { { ID.Gunpowder, 2 }, { ID.Casing, 1 }, { ID.Steel, 1 } },
            projectileOffset: 1.1f,
            stackSize: 10,
            durability: -1,
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.PipeBomb,
            gesture: ItemGesture.Shoot,
            speed: 1.0f,
            sfx: SfxID.Pistol,
            projectileInfo: new GrenadeProjectileInfo {
                Sprite = ID.PipeBomb,
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Spread = 2f, Recoil = 8f,
                LifeSpan = 132,
                Speed = 16,
                Gravity = -24f,
                Radius = 0.3f,
                FuseAfterLanding = 2f,
                Ammo = ID.PipeBomb,
                Blast = new ExplosionProjectileInfo {
                    Damage = 68,
                    Knockback = 20,
                    Radius = 3.5f,
                    Sprite = ID.BulletProjectile,
                    Class = ProjectileClass.Magic,
                    SkipSource = true, // spares the thrower
                    Ignites = true,
                    Flash = true,
                },
            },
            description: "A tightly packed pipe bomb. A heavier blast than a grenade, and it sets the blast zone on fire.",
            materials: new Dictionary<ID, int> { { ID.Gunpowder, 3 }, { ID.Casing, 2 }, { ID.Steel, 2 } },
            projectileOffset: 1.1f,
            stackSize: 10,
            durability: -1,
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.Molotov,
            gesture: ItemGesture.Shoot,
            speed: 1.1f,
            sfx: SfxID.Pistol,
            projectileInfo: new MolotovProjectileInfo {
                Sprite = ID.Molotov,
                Damage = 0,
                Knockback = 0,
                CritChance = 0,
                Spread = 2f, Recoil = 8f,
                LifeSpan = 132,
                Speed = 15,
                Gravity = -24f,
                Radius = 0.3f,
                FuseAfterLanding = 0.3f,
                FireRadius = 3.2f,
                Ammo = ID.Molotov,
            },
            description: "A bottle of burning fuel. It shatters on impact and sets everything nearby alight.",
            materials: new Dictionary<ID, int> { { ID.Glass, 2 }, { ID.Fabric, 1 }, { ID.Gunpowder, 1 } },
            projectileOffset: 1.1f,
            stackSize: 10,
            durability: -1,
            holdoutOffset: new Vector2(0.5f, 0)
        );

        AddToolDefinition(
            id: ID.FlareGun,
            gesture: ItemGesture.Shoot,
            speed: 0.9f,
            sfx: SfxID.Pistol,
            projectileInfo: new FlameProjectile {
                Sprite = ID.BulletProjectile,
                Damage = 4,
                Knockback = 9,
                CritChance = 10,
                Spread = 1.5f, Recoil = 7f,
                LifeSpan = 10000,
                Speed = 60,
                Radius = 0.1f,
                Ammo = ID.IncendiaryBullet,
                Penetration = 1,
            },
            description: "A flare gun that fires incendiary rounds, setting targets ablaze.",
            materials: new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Plank, 2 } },
            projectileOffset: 1.4f,
            holdoutOffset: new Vector2(0.4f, -0.25f)
        );
    }

    /// <summary>Length of the EquipShoot clip at animator speed 1. A ranged weapon's
    /// cooldown is this divided by its <see cref="ToolSpec.Speed"/>.</summary>
    private const float ShootClipSeconds = 1f / 6f;

    private static float ShootCooldown(float seconds) => ShootClipSeconds / seconds;

    /// <summary>Every bow is the same weapon with different numbers: it looses one arrow
    /// (<paramref name="arrowSpeed"/> units a second, <paramref name="damage"/> on a hit)
    /// once every <paramref name="drawSeconds"/>.</summary>
    private static ToolSpec Bow(
        ID id, float drawSeconds, int damage, float arrowSpeed,
        float knockback, float crit, int durability, string description, Dictionary<ID, int> materials)
    {
        return new ToolSpec
        {
            Id = id,
            Gesture = ItemGesture.Shoot, Sfx = SfxID.Sword,
            Speed = ShootCooldown(drawSeconds), Damage = damage, Knockback = knockback, CritChance = crit,
            Spread = 0.6f, Recoil = knockback * 0.5f,
            ProjectileSpeed = arrowSpeed, Radius = 0.15f, Ammo = ID.Arrow, Sprite = ID.Arrow,
            LifeSpan = 10000, Durability = durability, ProjectileOffset = 1f, Gravity = -18f,
            Description = description,
            Materials = materials,
            HoldoutOffset = new Vector2(0.6f, 0),
        };
    }

    private sealed class ToolSpec
    {
        public ID Id;
        public ItemGesture Gesture = ItemGesture.Swing;
        public SfxID Sfx = SfxID.Sword;
        public float Speed = 1;
        public int Range = 1;
        public int Damage;
        public float Knockback;
        public float CritChance;
        public float Spread;
        public float Recoil;
        public float Lunge;
        public float ProjectileSpeed = 1;
        public float Gravity;
        public float Radius;
        public int Breaking;
        public OperationType Operation = OperationType.None;
        /// <summary>Swing targets: 0 hits everything in the arc, 1 hits only the closest.</summary>
        public int Targets;
        public ID Ammo;
        public ID Sprite;
        public int Penetration;
        public int LifeSpan;
        public StatusEffect HitEffect;
        public bool HitEffectOnCrit;
        public int StackSize = 1;
        public int Durability = 400;
        public Vector2 HoldoutOffset;
        public int RotationOffset;
        public float ProjectileOffset;
        public string Description = "";
        public Dictionary<ID, int> Materials;
    }

    private static readonly ToolSpec[] ToolSpecs =
    {
        new ToolSpec {
            Id = ID.Dagger,
            Speed = 2.0f, Damage = 4, Knockback = 6, CritChance = 15,
            ProjectileSpeed = 2, Radius = 2f, Breaking = 1, Operation = OperationType.Cutting,
            Targets = 1, Durability = 300,
            Description = "A quick, short-bladed dagger. The fastest strike there is, but it only ever finds one target.",
            Materials = new Dictionary<ID, int> { { ID.Flint, 2 }, { ID.Sticks, 1 } },
            HoldoutOffset = new Vector2(0.5f, 0),
        },
        new ToolSpec {
            Id = ID.Rapier,
            Speed = 1.8f, Damage = 6, Knockback = 8, CritChance = 20,
            Gesture = ItemGesture.Thrust,
            ProjectileSpeed = 1.6f, Radius = 2f, Breaking = 1, Operation = OperationType.Cutting,
            Targets = 1, Lunge = 2f, HitEffect = WeaponEffects.Bleeding, HitEffectOnCrit = true,
            Description = "A swift rapier. Its strikes lunge you forward, and its crits leave a bleeding wound, but it only ever finds one target.",
            Materials = new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Stake, 1 } },
            HoldoutOffset = new Vector2(0.6f, 0), RotationOffset = 45,
        },
        new ToolSpec {
            Id = ID.SteelSword,
            Speed = 1.3f, Damage = 10, Knockback = 14, CritChance = 10,
            ProjectileSpeed = 1, Radius = 1.5f, Breaking = 1, Operation = OperationType.Cutting,
            Description = "A sharp steel sword, balanced for battle.",
            Materials = new Dictionary<ID, int> { { ID.Steel, 3 }, { ID.Stake, 2 } },
            HoldoutOffset = new Vector2(0.6f, 0),
        },
        new ToolSpec {
            Id = ID.Femur,
            Speed = 1.3f, Damage = 6, Knockback = 12, CritChance = 10,
            ProjectileSpeed = 1.65f, Radius = 2.6f, Breaking = 1, Operation = OperationType.Cutting,
            Durability = 75,
            Description = "A heavy leg bone from someone's remains. Slow to swing, but it sweeps through everything in front of it.",
            Materials = new Dictionary<ID, int> { { ID.Stake, 1 } },
            HoldoutOffset = new Vector2(0.6f, 0),
        },
        new ToolSpec {
            Id = ID.Sledgehammer,
            Speed = 0.6f, Damage = 6, Knockback = 20, CritChance = 5,
            ProjectileSpeed = 1.2f, Radius = 2f, Breaking = 1, Operation = OperationType.Cutting,
            HitEffect = WeaponEffects.Stagger, HitEffectOnCrit = true,
            Description = "A heavy sledgehammer. The slowest weapon there is, but its crits stagger everything in its arc.",
            Materials = new Dictionary<ID, int> { { ID.Flint, 2 }, { ID.Stake, 2 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },

        new ToolSpec {
            Id = ID.Javelin,
            Gesture = ItemGesture.Shoot,
            Speed = 0.8f, Damage = 4, Knockback = 20, CritChance = 15,
            Spread = 1.5f,
            ProjectileSpeed = 20, Radius = 0.3f, Ammo = ID.Javelin, Sprite = ID.Javelin, Penetration = 1,
            LifeSpan = 10000, Gravity = -22f,
            HitEffect = WeaponEffects.Bleeding, HitEffectOnCrit = true,
            StackSize = 40, Durability = -1, ProjectileOffset = 1.016f, RotationOffset = 45,
            Description = "A light throwing javelin. It flies straight and true, without dragging the thrower along.",
            Materials = new Dictionary<ID, int> { { ID.Stake, 1 }, { ID.Flint, 1 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },

        new ToolSpec {
            Id = ID.Spear,
            Gesture = ItemGesture.Thrust,
            Speed = 1.1f, Damage = 6, Knockback = 12, CritChance = 10,
            ProjectileSpeed = 1.1f, Radius = 2.2f, Breaking = 1, Operation = OperationType.Cutting,
            Targets = 0, Lunge = 1f,
            Description = "A long thrusting spear. Its reach skewers everything in front of you.",
            Materials = new Dictionary<ID, int> { { ID.Sticks, 4 }, { ID.Flint, 1 } },
            HoldoutOffset = new Vector2(0.75f, 0), RotationOffset = 45,
        },

        // Bows trade rate of fire for reach and punch.
        Bow(ID.ShortBow, drawSeconds: 0.45f, damage: 6, arrowSpeed: 24, knockback: 8, crit: 10, durability: 300,
            description: "A short, quick-drawing bow. Light arrows fly a little slow, but they hit like a mule's kick.",
            materials: new Dictionary<ID, int> { { ID.Sticks, 4 }, { ID.Fabric, 1 } }),
        Bow(ID.LongBow, drawSeconds: 0.85f, damage: 12, arrowSpeed: 30, knockback: 12, crit: 15, durability: 400,
            description: "A tall bow of seasoned wood. Slow to draw, but the arrow flies further and hits far harder.",
            materials: new Dictionary<ID, int> { { ID.Sticks, 8 }, { ID.Fabric, 2 } }),
        Bow(ID.CompoundBow, drawSeconds: 1.15f, damage: 16, arrowSpeed: 36, knockback: 16, crit: 20, durability: 500,
            description: "Pulleys and steel limbs store the draw for you. Every arrow leaves flat, fast, and with a wicked bite.",
            materials: new Dictionary<ID, int> { { ID.Steel, 3 }, { ID.Plank, 2 }, { ID.Fabric, 1 } }),
        Bow(ID.Crossbow, drawSeconds: 1.5f, damage: 20, arrowSpeed: 42, knockback: 20, crit: 25, durability: 600,
            description: "A steel-armed crossbow. The longest reload there is, but nothing else throws an arrow as fast or as hard.",
            materials: new Dictionary<ID, int> { { ID.Steel, 4 }, { ID.Plank, 3 }, { ID.Fabric, 1 } }),

        new ToolSpec {
            Id = ID.Pistol,
            Gesture = ItemGesture.Shoot, Sfx = SfxID.Pistol,
            Speed = 0.6f, Damage = 10, Knockback = 10, CritChance = 10,
            Spread = 1.2f, Recoil = 7f,
            ProjectileSpeed = 60, Radius = 0.1f, Ammo = ID.Bullet, Sprite = ID.BulletProjectile,
            Penetration = 1, LifeSpan = 10000, ProjectileOffset = 1.016f,
            Description = "Compact pistol, quick draw and moderate damage.",
            Materials = new Dictionary<ID, int> { { ID.Wood, 2 } },
            HoldoutOffset = new Vector2(0.4f, -0.25f),
        },
        new ToolSpec {
            Id = ID.Shotgun,
            Gesture = ItemGesture.Shoot, Sfx = SfxID.Pistol,
            Speed = 0.7f, Damage = 6, Knockback = 10, CritChance = 5,
            Recoil = 14f,
            ProjectileSpeed = 60, Radius = 0.1f, Ammo = ID.ShotgunRound, Sprite = ID.BulletProjectile,
            LifeSpan = 10000, ProjectileOffset = 1.4f,
            Description = "A pump-action shotgun that looses a spread of shells.",
            Materials = new Dictionary<ID, int> { { ID.Steel, 3 }, { ID.Wood, 2 } },
            HoldoutOffset = new Vector2(0.4f, -0.25f),
        },
        new ToolSpec {
            Id = ID.Minigun,
            Gesture = ItemGesture.Shoot, Sfx = SfxID.Minigun,
            Speed = 2f, Damage = 6, Knockback = 7, CritChance = 10,
            Spread = 2.5f, Recoil = 5f,
            ProjectileSpeed = 60, Radius = 0.1f, Ammo = ID.Bullet, Sprite = ID.BulletProjectile,
            Penetration = 1, LifeSpan = 10000, ProjectileOffset = 1.4f, Durability = -1,
            Description = "Squad-fire minigun, unleashes a hail of bullets.",
            Materials = new Dictionary<ID, int> { { ID.Wood, 2 } },
            HoldoutOffset = new Vector2(0.4f, 0),
        },

        new ToolSpec {
            Id = ID.CrudePickaxe,
            Speed = 2.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 4, Radius = 2, Breaking = 1, Operation = OperationType.Mining,
            Targets = 1, Durability = 150,
            Description = "A rough pickaxe for early mining.",
            Materials = new Dictionary<ID, int> { { ID.Sticks, 2 }, { ID.Flint, 1 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.LeadPickaxe,
            Speed = 1.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2.5f, Radius = 2, Breaking = 2, Operation = OperationType.Mining,
            Targets = 1,
            Description = "Basic pickaxe for gathering stone and ores.",
            Materials = new Dictionary<ID, int> { { ID.Sticks, 2 }, { ID.Lead, 2 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.CrudeHatchet,
            Speed = 2.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2, Radius = 2, Breaking = 1, Operation = OperationType.Chopping,
            Targets = 1, Durability = 300,
            Description = "A rough hatchet for early woodcutting.",
            Materials = new Dictionary<ID, int> { { ID.Sticks, 2 }, { ID.Flint, 1 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.LeadHatchet,
            Speed = 1.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2.5f, Radius = 2, Breaking = 1, Operation = OperationType.Chopping,
            Targets = 1,
            Description = "Stone hatchet for chopping wood.",
            Materials = new Dictionary<ID, int> { { ID.Sticks, 2 }, { ID.Lead, 2 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.SteelAxe,
            Speed = 1.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2.5f, Radius = 2, Breaking = 2, Operation = OperationType.Chopping,
            Description = "Axe forged from metal for tougher timber.",
            Materials = new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Stake, 5 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.SteelPickaxe,
            Speed = 1.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2.5f, Radius = 2, Breaking = 3, Operation = OperationType.Mining,
            Targets = 1,
            Description = "A pickaxe forged from steel for tougher stone.",
            Materials = new Dictionary<ID, int> { { ID.Steel, 2 }, { ID.Stake, 5 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.DiamondAxe,
            Speed = 1.4f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2, Radius = 2, Breaking = 4, Operation = OperationType.Chopping,
            Description = "A premium diamond axe for efficient cutting.",
            Materials = new Dictionary<ID, int> { { ID.Brick, 1 }, { ID.Stake, 2 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
        new ToolSpec {
            Id = ID.Hammer,
            Speed = 2.8f, Damage = 2, Knockback = 10, CritChance = 10,
            ProjectileSpeed = 2, Radius = 2, Breaking = 3, Operation = OperationType.Dismantling,
            Description = "A rough mallet. The only tool that takes a placed structure apart intact.",
            Materials = new Dictionary<ID, int> { { ID.Flint, 1 }, { ID.Sticks, 2 } },
            HoldoutOffset = new Vector2(0.65f, 0),
        },
    };

    private static void AddToolDefinition(ToolSpec spec)
    {
        AddToolDefinition(
            id: spec.Id,
            gesture: spec.Gesture,
            sfx: spec.Sfx,
            stackSize: spec.StackSize,
            speed: spec.Speed,
            range: spec.Range,
            projectileInfo: BuildProjectile(spec),
            durability: spec.Durability,
            holdoutOffset: spec.HoldoutOffset,
            rotationOffset: spec.RotationOffset,
            projectileOffset: spec.ProjectileOffset,
            description: spec.Description,
            materials: spec.Materials
        );
    }

    private static ProjectileInfo BuildProjectile(ToolSpec spec)
    {
        // A thrown weapon is ranged even when it needs no ammo of its own.
        if (spec.Ammo != ID.Null || spec.Gesture == ItemGesture.Shoot)
        {
            return new RangedProjectileInfo
            {
                Sprite = spec.Sprite == ID.Null ? spec.Id : spec.Sprite,
                Damage = spec.Damage,
                Knockback = spec.Knockback,
                CritChance = spec.CritChance,
                Spread = spec.Spread,
                Recoil = spec.Recoil,
                LifeSpan = spec.LifeSpan,
                Speed = spec.ProjectileSpeed,
                Gravity = spec.Gravity,
                Radius = spec.Radius,
                Penetration = spec.Penetration,
                Ammo = spec.Ammo,
                HitEffect = spec.HitEffect,
                HitEffectOnCrit = spec.HitEffectOnCrit,
            };
        }

        MeleeProjectileInfo melee = spec.Gesture == ItemGesture.Thrust
            ? new ThrustProjectileInfo()
            : new SwingProjectileInfo();
        melee.Damage = spec.Damage;
        melee.Knockback = spec.Knockback;
        melee.CritChance = spec.CritChance;
        melee.Speed = spec.ProjectileSpeed;
        melee.Radius = spec.Radius;
        melee.Breaking = spec.Breaking;
        melee.OperationType = spec.Operation;
        melee.Targets = spec.Targets;
        melee.Lunge = spec.Lunge;
        melee.HitEffect = spec.HitEffect;
        melee.HitEffectOnCrit = spec.HitEffectOnCrit;
        return melee;
    }
}
