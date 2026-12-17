using UnityEngine;

public class GUICraft : GUIStorage
{
    protected override string PanelSprite => Mode == TradeMode.Shop ? "GUI/Shop" : "GUI/Crafting";

    public Storage DefaultStorage;
    public CraftInfo ActiveCraftInfo { get; private set; }
    /// <summary>What clicking a slot does while a window is open. Crafting is the default, so
    /// the player's own pool always crafts.</summary>
    public TradeMode Mode { get; private set; }

    /// <summary>Short name of what a slot click does, shown in the HUD.</summary>
    public string ActionLabel => Mode switch
    {
        TradeMode.Shop => "buy",
        TradeMode.Sell => "sell",
        TradeMode.Pick => "select",
        _ => "craft",
    };

    /// <summary>Recipe label: what the hovered stock costs when trading, its recipe when crafting.</summary>
    public override string HoveredItemDetails
    {
        get
        {
            if (CurrentSlot is not { Stack: > 0 } slot) return "";
            return Mode switch
            {
                TradeMode.Shop => $"price: {ShopPrice(slot.ID)}",
                TradeMode.Sell =>
                    $"sells for {Trade.Format(Trade.Worth(slot.ID))} (you have {Main.PlayerInfo?.Storage?.GetAmount(slot.ID) ?? 0})",
                TradeMode.Pick => "left click to select",
                _ => ItemRecipe.GetRecipe(slot.ID)?.DescribeIngredients(colored: true) ?? "",
            };
        }
    }

    private string ShopPrice(ID itemId)
    {
        int price = ActiveCraftInfo?.PriceOf(itemId) ?? Trade.Worth(itemId);
        return Trade.Colored(Trade.Format(price), Trade.CanAfford(ID.Null, 0, price));
    }

    public void UseDefaultStorage()
    {
        ActiveCraftInfo = null;
        Mode = TradeMode.Craft;
        ShowStorage(DefaultStorage);
    }

    /// <summary>Shows a menu in the given mode: its slots then do whatever that mode says.</summary>
    public void Use(CraftInfo menu, TradeMode mode)
    {
        ActiveCraftInfo = menu;
        Mode = mode;
        ShowStorage(menu.GetStoragePool());
    }

    /// <summary>Shows the construction picker: its slots list the placeable block catalog
    /// and clicking one selects it for placement.</summary>
    public void UsePalette(Storage palette)
    {
        ActiveCraftInfo = null;
        Mode = TradeMode.Pick;
        ShowStorage(palette);
    }

    protected override void ActionPrimaryDown() => QueueOrCraftItem();

    protected override void ActionSecondaryKey() => QueueOrCraftItem();

    private void QueueOrCraftItem()
    {
        if (CurrentSlot is not { Stack: > 0 } slot) return;
        Item item = Item.GetItem(slot.ID);

        // A shop sells its stock for coins; a collector's window buys the clicked item;
        // a station crafts from the recipe.
        if (Mode == TradeMode.Shop)
        {
            Buy(item);
            return;
        }

        if (Mode == TradeMode.Sell)
        {
            Sell(item);
            return;
        }

        if (Mode == TradeMode.Pick)
        {
            ConstructionPalette.Pick(item.ID);
            return;
        }

        if (!ItemRecipe.Dictionary.TryGetValue(item.ID, out ItemRecipe recipe) || !recipe.IsCraftable())
            return;

        GUIStorageSlot craftSlot = GetSlot(CurrentSlotKey);
        int[] playerBefore = SnapshotStacks(GUIMain.StorageInv?.Storage);
        ID cursorIdBefore = GUICursor.Data.ID;
        int cursorBefore = GUICursor.Data.Stack;
        if (!Main.CreativeMode) FlyIngredients(recipe, craftSlot);

        if (!ItemRecipe.CraftNow(item.ID, ActiveCraftInfo)) return;

        Main.PlayerInfo?.Machine?.SetState<MobCraftState>();
        bool queued = recipe.Time > 0 && item.Type != ItemType.Structure && ActiveCraftInfo != null;
        if (!queued) FlyCraftedItem(item.ID, craftSlot, playerBefore, cursorIdBefore, cursorBefore);
    }

    private static void FlyIngredients(ItemRecipe recipe, GUIStorageSlot craftSlot)
    {
        if (craftSlot == null || recipe.Ingredients == null) return;
        foreach (var ingredient in recipe.Ingredients)
        {
            GUIStorageSlot source = FindSlotWith(ingredient.Key);
            if (source == null) continue;
            GUIEffect.FlyItem(ingredient.Key, source.Icon.rectTransform, craftSlot.Icon.rectTransform);
            GUIEffect.Punch(source.Icon.rectTransform);
        }
        if (recipe.Ingredients.Count > 0) GUIEffect.Punch(craftSlot.Icon.rectTransform);
    }

    private static GUIStorageSlot FindSlotWith(ID itemID)
    {
        GUIStorageSlot slot = FindSlotWith(GUIMain.StorageInv, itemID);
        if (slot != null) return slot;
        if (GUIMain.BackpackInv is { Showing: true })
        {
            slot = FindSlotWith(GUIMain.BackpackInv, itemID);
            if (slot != null) return slot;
        }
        return GUIMain.Storage is { Showing: true } ? FindSlotWith(GUIMain.Storage, itemID) : null;
    }

    private static GUIStorageSlot FindSlotWith(GUIStorage window, ID itemID)
    {
        if (window?.Storage?.List == null) return null;
        for (int i = 0; i < window.Storage.List.Count; i++)
        {
            if (window.Storage.List[i].ID != itemID || window.Storage.List[i].Stack <= 0) continue;
            GUIStorageSlot slot = window.GetSlot(i);
            if (slot != null && slot.gameObject.activeInHierarchy) return slot;
        }
        return null;
    }

    private static int[] SnapshotStacks(Storage storage)
    {
        int[] stacks = new int[storage?.List?.Count ?? 0];
        for (int i = 0; i < stacks.Length; i++) stacks[i] = storage.List[i].Stack;
        return stacks;
    }

    private static void FlyCraftedItem(ID itemID, GUIStorageSlot craftSlot, int[] playerBefore,
        ID cursorIdBefore, int cursorBefore)
    {
        if (craftSlot == null) return;
        bool cursorTook = GUICursor.Data.ID == itemID &&
                          (cursorIdBefore != itemID || GUICursor.Data.Stack > cursorBefore);
        if (cursorTook)
        {
            GUIEffect.Punch(craftSlot.Icon.rectTransform);
            return;
        }
        RectTransform target = FindIncreasedSlot(itemID, playerBefore);
        if (target == null) return;
        GUIEffect.Punch(craftSlot.Icon.rectTransform);
        GUIEffect.Punch(target);
    }

    private static RectTransform FindIncreasedSlot(ID itemID, int[] before)
    {
        Storage player = GUIMain.StorageInv?.Storage;
        if (player?.List == null) return null;
        for (int i = 0; i < player.List.Count && i < before.Length; i++)
            if (player.List[i].ID == itemID && player.List[i].Stack > before[i])
                return GUIMain.StorageInv.GetSlot(i)?.Icon.rectTransform;
        return null;
    }

    private void Buy(Item item)
    {
        Storage stock = ActiveCraftInfo?.GetStoragePool();
        if (stock == null || stock.GetAmount(item.ID) <= 0) return;

        int price = ActiveCraftInfo.PriceOf(item.ID);
        if (!Trade.TryPay(price)) return;

        stock.RemoveItem(item.ID, 1);
        ItemRecipe.GiveItem(item.ID, ItemRecipe.GetRecipe(item.ID)?.Stack ?? 1);
        GUIMain.RefreshStorage();
    }

    /// <summary>Sells one of the listed scrap out of the player's inventory, paying out
    /// coins worth it.</summary>
    private static void Sell(Item item)
    {
        Storage player = Main.PlayerInfo?.Storage;
        if (player == null || player.RemoveItem(item.ID, 1) > 0) return;

        Audio.PlaySFX(SfxID.Item);
        Trade.Pay(player, Trade.Worth(item.ID));
    }
}
