using System.Collections.Generic;
using System.Text;
using UnityEngine;
 
public partial class ItemRecipe 
{
    private const string ShortageColor = "#FF5555";
    private const string FulfilledColor = "#8FE38F";
    private const float BonusCraftChance = 0.12f;

    public static readonly Dictionary<ID, ItemRecipe> Dictionary = new Dictionary<ID, ItemRecipe>();

    public int Stack;
    public int Time;
    public Dictionary<ID, int> Ingredients;
    public string[] Modifiers;
 
    public static ItemRecipe GetRecipe(ID stringID) =>
        Dictionary.TryGetValue(stringID, out ItemRecipe recipe) ? recipe : null;
    
    public static void AddRecipe(ID stringID, Dictionary<ID, int> ingredients, int stack, int time, string[] modifiers)
    {
        Dictionary.Add(stringID, new ItemRecipe()
        {
            Stack = stack,
            Ingredients = ingredients,
            Time = time,
            Modifiers = modifiers,
        });
    }

    private const float CraftReach = 4f;

    public static List<Storage> Sources()
    {
        List<Storage> sources = new List<Storage>();
        AddPlayer(sources, Main.PlayerInfo);

        foreach (PlayerInfo player in Party(true))
            AddPlayer(sources, player);

        if (GUIMain.Storage is { Showing: true })
            AddSource(sources, GUIMain.Storage.Storage);

        AddShelves(sources);

        return sources;
    }

    /// <summary>The player's inventory, plus their backpack when they carry one.</summary>
    private static void AddPlayer(List<Storage> sources, PlayerInfo player)
    {
        if (player == null) return;
        AddSource(sources, player.Storage);
        if (player.Backpack is { Capacity: > 0 } backpack) AddSource(sources, backpack);
    }

    private static void AddShelves(List<Storage> sources)
    {
        if (Main.Player == null) return;

        Vector3 playerPosition = Main.Player.transform.position;
        foreach (var chunk in EntityStaticLoad.ActiveEntities.Values)
            foreach (EntityMachine machine in chunk.Item2)
            {
                if (machine == null || machine is not ShelfMachine || machine.Info is not ContainerInfo shelf) continue;
                if (Helper.SquaredDistance(machine.transform.position, playerPosition) > CraftReach * CraftReach) continue;

                AddSource(sources, shelf.Storage);
            }
    }

    private static List<Storage> FarSources()
    {
        List<Storage> sources = new List<Storage>();
        foreach (PlayerInfo player in Party(false))
            AddPlayer(sources, player);
        return sources;
    }

    private static IEnumerable<PlayerInfo> Party(bool inReach)
    {
        if (global::Save.Inst?.players == null) yield break;

        foreach (PlayerInfo player in global::Save.Inst.players)
        {
            if (player == null || player == Main.PlayerInfo || player.Destroyed ||
                player.Machine == null || player.PlayerStatus == PlayerStatus.Incapacitated ||
                InReach(player) != inReach)
                continue;
            yield return player;
        }
    }

    private static bool InReach(PlayerInfo player)
    {
        if (Main.Player == null) return false;

        return Helper.SquaredDistance(player.Machine.transform.position, Main.Player.transform.position) <=
               CraftReach * CraftReach;
    }

    private static void AddSource(List<Storage> sources, Storage storage)
    {
        if (storage == null || sources.Contains(storage)) return;
        sources.Add(storage);
    }

    public static int AmountIn(List<Storage> sources, ID item)
    {
        int amount = 0;
        foreach (Storage storage in sources)
            amount += storage.GetAmount(item);
        return amount;
    }

    public static void RemoveFrom(List<Storage> sources, ID item, int amount)
    {
        foreach (Storage storage in sources)
        {
            amount = storage.RemoveItem(item, amount);
            if (amount <= 0) break;
        }
    }

    private static bool HasIngredients(List<Storage> sources, Dictionary<ID, int> ingredients)
    {
        foreach (var ingredient in ingredients)
        {
            if (AmountIn(sources, ingredient.Key) < ingredient.Value) return false;
        }
        return true;
    }

    public bool IsCraftable()
    {
        if (Main.CreativeMode) return true;
        return HasIngredients(Sources(), Ingredients);
    }

    public string DescribeIngredients(bool colored = false)
    {
        if (Ingredients == null || Ingredients.Count == 0) return "";

        List<Storage> sources = Sources();
        List<Storage> farSources = FarSources();
        StringBuilder text = new StringBuilder("Ingredients:");
        foreach (var ingredient in Ingredients)
        {
            Item item = Item.GetItem(ingredient.Key);
            int have = AmountIn(sources, ingredient.Key);
            int far = AmountIn(farSources, ingredient.Key);
            string line = far > 0
                ? $"{item.Name} x {ingredient.Value} ({have} + {far} too far)"
                : $"{item.Name} x {ingredient.Value} ({have})";
            text.Append('\n').Append(colored
                ? $"<color={(have < ingredient.Value ? ShortageColor : FulfilledColor)}>{line}</color>"
                : line);
        }
        return text.ToString();
    }
    
    public static bool CraftNow(ID stringID, CraftInfo station)
    {
        if (!TakeIngredients(stringID)) return false;

        ItemRecipe recipe = Dictionary[stringID];
        if (recipe.Time > 0 && Item.GetItem(stringID).Type != ItemType.Structure && station != null)
        {
            station.Pending.Add(stringID);
            StorageSync.SendCraftUpdate(station.uid, station.GetStoragePool(), station.Pending);
            return true;
        }

        Tutorial.OnCraft(stringID);
        GiveItem(stringID, RollCraftStack(stringID));
        return true;
    }

    private static int RollCraftStack(ID itemID)
    {
        int stack = GetRecipe(itemID)?.Stack ?? 1;
        bool resource = Item.GetItem(itemID)?.Type is ItemType.Material or ItemType.Block;
        return resource && UnityEngine.Random.value < BonusCraftChance ? stack * 2 : stack;
    }

    public static ItemSlot CreateCraftedSlot(ID itemID)
    {
        ItemSlot slot = new ItemSlot(itemID, RollCraftStack(itemID));
        ItemAffixes.ApplyCraft(slot);
        return slot;
    }

    public static void GiveItem(ID stringID, int stack)
    {
        ItemSlot craftedItem = new ItemSlot(stringID, stack);
        ItemAffixes.ApplyCraft(craftedItem);

        if (Main.PlayerInfo != null)
            FloatingText.ShowItem(Main.PlayerInfo.position + Vector3.up, craftedItem, false);
        
        if (GUICursor.Data.isEmpty() || GUICursor.Data.isSame(craftedItem))
        {
            GUICursor.Data.Add(craftedItem);
            Audio.PlaySFX(SfxID.Item);
            GUICursor.UpdateCursorSlot();
        }
        
        if (craftedItem.Stack <= 0) return;

        Main.PlayerInfo.Storage.AddItem(craftedItem, Main.PlayerInfo.Storage.Key);
    }

    public static bool TakeIngredients(ID stringID)
    {
        if (Main.CreativeMode) return true;

        List<Storage> sources = Sources();
        if (!HasIngredients(sources, Dictionary[stringID].Ingredients)) return false;

        Audio.PlaySFX(SfxID.Item);
        foreach (var ingredient in Dictionary[stringID].Ingredients)
            RemoveFrom(sources, ingredient.Key, ingredient.Value);
        return true;
    }
}
