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

        if (!ItemRecipe.Dictionary.TryGetValue(item.ID, out ItemRecipe recipe) || !recipe.IsCraftable())
            return;

        if (ItemRecipe.CraftNow(item.ID, ActiveCraftInfo))
            Main.PlayerInfo?.Machine?.SetState<MobCraftState>();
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
