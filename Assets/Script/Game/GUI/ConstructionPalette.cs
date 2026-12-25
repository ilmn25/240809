using System.Collections.Generic;
using UnityEngine;

public static class ConstructionPalette
{
    private const int SlotCount = 18;
    public static readonly Storage Palette = new (SlotCount) { SuppressSync = true };
    private static readonly ID[] BlockTierOrder = { ID.MulchBlock, ID.BrickBlock, ID.MarbleBlock };
    private static readonly HashSet<ID> Excluded = new () { ID.BackroomBlock, ID.SandBlock };
    private static readonly List<ID> Catalog = BuildCatalog();

    static ConstructionPalette()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            ItemSlot slot = Palette.List[i];
            slot.ID = i < Catalog.Count ? Catalog[i] : ID.Null;
            slot.Stack = slot.ID != ID.Null ? 1 : 0;
        }
    }

    private static int _leaveFrame = -1;
    private static readonly ItemSlot HandSlot = new();

    public static ConstructionStationMachine Station { get; private set; }
    public static ID Selected { get; private set; } = ID.Null;
    public static bool Placing => Selected != ID.Null;
    public static ItemSlot SelectedSlot => Placing && Has(Selected) ? HandSlot : null;
    public static bool ClickConsumed => _leaveFrame == Time.frameCount;

    public static bool IsPaletteItem(Item item) =>
        item != null && (item.ID == ID.MiningBox ||
        item.Type == ItemType.Block && item.ID != ID.OverlayBlock && !Excluded.Contains(item.ID) && ItemRecipe.GetRecipe(item.ID) != null);

    public static bool Has(ID id)
    {
        if (id == ID.MiningBox) return true;
        return ItemRecipe.GetRecipe(id)?.IsCraftable() ?? false;
    }

    public static void Consume(ID id)
    {
        if (id == ID.MiningBox || ItemRecipe.GetRecipe(id) == null) return;
        ItemRecipe.TakeIngredients(id);
    }

    private static List<ID> BuildCatalog()
    {
        List<ID> ids = new () { ID.MiningBox };
        foreach (ID id in BlockTierOrder)
            if (IsPaletteItem(Item.GetItem(id)) && !ids.Contains(id)) ids.Add(id);
        foreach (Item item in Item.All)
            if (IsPaletteItem(item) && item.ID != ID.MiningBox && !ids.Contains(item.ID)) ids.Add(item.ID);
        return ids;
    }

    public static void Open(ConstructionStationMachine station)
    {
        Station = station;
        Audio.PlaySFX(SfxID.Text);
        GUIMain.HudHidden = false;
        GUIMain.Show(true);
        GUIMain.GUICraft.UsePalette(Palette);
        GUIMain.RefreshStorage();
    }

    public static bool IsOpenFor(ConstructionStationMachine station) =>
        Station == station && GUIMain.Showing && GUIMain.GUICraft.Mode == TradeMode.Pick;

    public static void Leave()
    {
        if (GUIMain.GUICraft.Mode != TradeMode.Pick) return;
        _leaveFrame = Time.frameCount;
        ClearSelection();
        GUIMain.GUICraft.CloseMenu();
    }

    public static void Close()
    {
        Station = null;
        ClearSelection();
        GUIMain.GUICraft.CloseMenu();
    }

    public static void Reset() => Close();

    public static void Pick(ID id)
    {
        if (!IsPaletteItem(Item.GetItem(id))) return;
        Selected = Selected == id ? ID.Null : id;
        if (Selected != ID.Null)
        {
            HandSlot.ID = Selected;
            HandSlot.Stack = 1;
            HandSlot.Durability = Item.GetItem(Selected).Durability;
        }
        Audio.PlaySFX(SfxID.Item);
        Inventory.RefreshHeldItem(Main.PlayerInfo);
        GUIMain.RefreshStorage();
    }

    private static void ClearSelection()
    {
        if (Selected == ID.Null) return;
        Selected = ID.Null;
        Inventory.RefreshHeldItem(Main.PlayerInfo);
    }

    public static void Update()
    {
        if (Station == null) return;
        if (Station.Info == null || Station.Info.Destroyed)
        {
            Close();
            return;
        }
        float range = ConstructionStationMachine.ZoneRadius;
        if (Main.Player == null ||
            Helper.SquaredDistance(Main.Player.transform.position, Station.transform.position) > range * range)
            Close();
    }
}
