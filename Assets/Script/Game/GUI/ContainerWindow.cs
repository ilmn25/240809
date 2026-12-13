using UnityEngine;

/// <summary>The window that shows a party member's inventory. Looking at a bag is UI, so it
/// is driven from the viewer's screen instead of from the owner's machine: the owner keeps
/// following, fighting and working while its bag is open. A bag opened in the world closes
/// once the viewer walks away; one opened from the player list stays open.
/// </summary>
public static class ContainerWindow
{
    /// <summary>How close the viewer must be to the owner for the bag to open and stay open.</summary>
    public const float ProximityRange = ItemRecipe.Reach;

    /// <summary>Party member whose bag is on screen; null when no player bag is shown.</summary>
    public static PlayerInfo Owner { get; private set; }

    private static int _viewerIndex;
    private static bool _requireProximity;

    public static bool IsShowing(PlayerInfo owner) =>
        owner != null && Owner == owner && GUIMain.Storage.Showing &&
        GUIMain.Storage.TargetStorage == owner.Storage;

    public static void Toggle(PlayerInfo owner, bool requireProximity = true)
    {
        if (IsShowing(owner))
            Close();
        else
            Open(owner, requireProximity);
    }

    public static void Open(PlayerInfo owner, bool requireProximity = true)
    {
        if (owner == null || Main.PlayerInfo == null) return;

        Audio.PlaySFX(SfxID.Text);

        GUIMain.Show(true);
        GUIMain.Storage.ShowStorage(owner.Storage);
        GUIMain.RefreshStorage();

        Owner = owner;
        _viewerIndex = Control.CurrentPlayerIndex;
        _requireProximity = requireProximity;
    }

    public static void Close()
    {
        if (Owner != null && GUIMain.Storage.Showing && GUIMain.Storage.TargetStorage == Owner.Storage)
            GUIMain.Storage.Show(false);
        Owner = null;
    }

    /// <summary>Drops a world-opened bag once the viewer is no longer standing next to the owner.</summary>
    public static void Update()
    {
        if (Owner == null) return;

        // Hidden by the player, covered by a full-screen menu, or taken over by another
        // window (a chest, a shop, a crafting station).
        if (!GUIMain.Showing || !GUIMain.Storage.Showing ||
            GUIMain.Storage.TargetStorage != Owner.Storage || GUIMain.GUIMenu.Showing)
        {
            Close();
            return;
        }

        if (Owner.Destroyed || Owner.Machine == null || Owner.PlayerStatus == PlayerStatus.Incapacitated ||
            Main.Player == null || Main.PlayerInfo == null || _viewerIndex != Control.CurrentPlayerIndex)
        {
            Close();
            return;
        }

        if (_requireProximity &&
            (Control.GetMovementAxis() != Vector2Int.zero ||
             Helper.SquaredDistance(Owner.Machine.transform.position, Main.Player.transform.position) >
             ProximityRange * ProximityRange))
            Close();
    }
}
