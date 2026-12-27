using UnityEngine;

/// <summary>Gnome brain: lobs the item it holds at players. It rides the nearest free rat
/// whenever it can, so the pair works together — the rat bites, fetches and carries items
/// while the gnome grabs and throws them.</summary>
public class GnomeMachine : GroundMobMachine, IItemFetcher
{
    private const int AlertDistance = 16;
    private const int DisengageDistance = 24;
    private const float ThrowRange = 10f;
    private const float MountRange = 12f;
    private const float FetchRange = 16f;
    private const float RideHeight = 0.45f;

    public RatMachine Riding;

    public bool Armed => Info.Equipment is { Stack: > 0 };

    public static Info CreateInfo()
    {
        return new GnomeInfo
        {
            HealthMax = 10,
            DistAttack = 1,
            DistAlert = AlertDistance,
            DistDisengage = DisengageDistance,
            DistEscape = DisengageDistance,
            DistRoam = 4,
            SpeedGround = 7,
            SpeedAir = 8,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        Riding = null;

        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobFetchItem());
        AddState(new MobThrowItem());
        AddState(new EquipSelectState());
    }

    public override void OnUpdate()
    {
        UpdateRide();

        if (Riding == null && (IsCurrentState<DefaultState>() || IsCurrentState<MobRoam>()) && TryMount()) return;

        if (!IsCurrentState<DefaultState>()) return;

        if (Armed)
        {
            UpdateThrow();
            return;
        }

        if (Riding != null) return;

        if (TryFetchItem()) return;
        SetState<MobRoam>();
    }

    private void UpdateRide()
    {
        if (Riding == null) return;
        if (Riding.Info == null || Riding.Info.Destroyed || Riding.Info.Machine == null)
        {
            Riding = null;
            Info.IsGrounded = false;
            return;
        }

        Vector3 seat = Riding.transform.position + Vector3.up * RideHeight;
        transform.position = seat;
        Info.position = seat;
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Info.SpeedCurrent = 0f;
        Info.IsGrounded = true;
    }

    private void UpdateThrow()
    {
        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.Health > 0);
        if (player == null)
        {
            if (Riding == null) SetState<MobRoam>();
            return;
        }

        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;

        if (Vector3.Distance(player.position, transform.position) <= ThrowRange)
        {
            SetState<MobThrowItem>();
            return;
        }

        if (Riding != null) return;
        SetState<MobChase>();
    }

    private bool TryFetchItem()
    {
        ItemInfo item = FindLooseItem(transform.position);
        if (item == null) return false;

        Info.Target = item;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFetchItem>();
        return true;
    }

    private bool TryMount()
    {
        if (EntityScan.FindNearest(transform.position, MountRange, IsFreeRat)?.Machine is not RatMachine rat) return false;

        Riding = rat;
        rat.Gnome = this;
        GetModule<PathingModule>().SetTarget(PathingTarget.None);
        if (!IsCurrentState<DefaultState>()) SetState<DefaultState>();
        return true;
    }

    private bool IsFreeRat(Info info) =>
        info.Machine is RatMachine rat && !rat.IsCarrying && !rat.IsRiding;

    /// <summary>Nearest collectible item lying in the world, whatever dropped it.</summary>
    public static ItemInfo FindLooseItem(Vector3 origin) =>
        EntityScan.FindNearest(origin, FetchRange,
            info => info is ItemInfo { Destroyed: false, CanPickUp: true }) as ItemInfo;

    public void PickUp(ItemInfo item)
    {
        Info.SetEquipment(item.item.Clone());
        item.Destroy();
        Info.CancelTarget();
    }

    /// <summary>Takes an item a rat carried over; the gnome throws it on its next turn.</summary>
    public void Receive(ItemSlot item) => Info.SetEquipment(item);
}
