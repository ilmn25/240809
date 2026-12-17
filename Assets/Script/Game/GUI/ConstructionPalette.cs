using System.Collections.Generic;
using UnityEngine;

public static class ConstructionPalette
{
    private const int SlotCount = 18;
    public static readonly Storage Palette = new (SlotCount) { SuppressSync = true };
    private static readonly List<ID> Catalog = BuildCatalog();
    private static readonly Dictionary<ID, int> Counts = new ();

    public static ConstructionStationMachine Station { get; private set; }
    public static ID Selected { get; private set; } = ID.Null;

    public static bool IsPaletteItem(Item item) =>
        item != null && (item.ID == ID.MiningBox ||
        item.Type == ItemType.Block && item.ID != ID.OverlayBlock && ItemRecipe.GetRecipe(item.ID) != null);

    public static bool Has(ID id) => id == ID.MiningBox || Count(Main.PlayerInfo?.Storage, id) +
                                     Count(Main.PlayerInfo?.Backpack, id) > 0;

    public static void Consume(ID id)
    {
        PlayerInfo player = Main.PlayerInfo;
        if (player == null) return;
        int remaining = player.Storage.RemoveItem(id, 1);
        if (remaining > 0) player.Backpack?.RemoveItem(id, remaining);
    }

    private static List<ID> BuildCatalog()
    {
        List<ID> ids = new () { ID.MiningBox };
        foreach (Item item in Item.All)
            if (IsPaletteItem(item) && item.ID != ID.MiningBox) ids.Add(item.ID);
        return ids;
    }

    private static int Count(Storage storage, ID id)
    {
        if (storage?.List == null) return 0;
        int count = 0;
        foreach (ItemSlot slot in storage.List)
            if (slot.ID == id) count += slot.Stack;
        return count;
    }

    public static void Open(ConstructionStationMachine station)
    {
        Station = station;
        Audio.PlaySFX(SfxID.Text);
        GUIMain.Show(true);
        GUIMain.GUICraft.UsePalette(Palette);
        SyncList();
        GUIMain.RefreshStorage();
    }

    public static void Close()
    {
        if (Station == null) return;
        Station = null;
        Selected = ID.Null;
        if (GUIMain.GUICraft.Mode == TradeMode.Pick)
            GUIMain.GUICraft.UseDefaultStorage();
    }

    public static void Reset()
    {
        Station = null;
        Selected = ID.Null;
    }

    public static void Pick(ID id)
    {
        if (!IsPaletteItem(Item.GetItem(id))) return;
        Selected = Selected == id ? ID.Null : id;
        Audio.PlaySFX(SfxID.Item);
        GUIMain.RefreshStorage();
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
        if (GUIMain.GUICraft.Mode != TradeMode.Pick || Main.Player == null ||
            Helper.SquaredDistance(Main.Player.transform.position, Station.transform.position) > range * range)
        {
            Deactivate();
            return;
        }
        SyncList();
    }

    private static void Deactivate()
    {
        ConstructionStationMachine station = Station;
        Close();
        station.SetActive(false);
    }

    private static void SyncList()
    {
        Counts.Clear();
        Collect(Main.PlayerInfo?.Storage);
        Collect(Main.PlayerInfo?.Backpack);

        bool changed = false;
        for (int i = 0; i < SlotCount; i++)
        {
            ItemSlot slot = Palette.List[i];
            ID id = i < Catalog.Count ? Catalog[i] : ID.Null;
            int stack = id == ID.MiningBox ? 1
                : id != ID.Null && Counts.TryGetValue(id, out int owned) ? owned : 0;
            if (slot.ID == id && slot.Stack == stack) continue;
            slot.ID = id;
            slot.Stack = stack;
            changed = true;
        }
        if (changed) GUIMain.GUICraft.Refresh();
    }

    private static void Collect(Storage storage)
    {
        if (storage?.List == null) return;
        foreach (ItemSlot slot in storage.List)
        {
            if (slot is not { Stack: > 0 } || slot.ID == ID.MiningBox) continue;
            if (!IsPaletteItem(Item.GetItem(slot.ID))) continue;
            Counts[slot.ID] = Counts.TryGetValue(slot.ID, out int owned) ? owned + slot.Stack : slot.Stack;
        }
    }
}
