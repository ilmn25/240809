using UnityEngine;

/// <summary>Gnome brain: lobs the item it holds at players. Unarmed it walks to an item a
/// rat knocked loose, or mounts a rat so the pair works together — the rat bites the item
/// loose, the gnome grabs and throws it.</summary>
public class GnomeMachine : GroundMobMachine, IItemFetcher
{
    private const int RatCount = 3;
    private const int AlertDistance = 16;
    private const int DisengageDistance = 24;
    private const float ThrowRange = 10f;
    private const float MountRange = 12f;
    private const float RideHeight = 0.45f;

    public RatMachine Riding;

    public bool Armed => Info.Equipment is { Stack: > 0 };

    public static Info CreateInfo()
    {
        return new GnomeInfo
        {
            HealthMax = 5,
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

        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobFetchItem());
        AddState(new MobThrowItem());
        AddState(new EquipSelectState());

        if (!Helper.IsHost()) return;
        for (int i = 0; i < RatCount; i++)
        {
            Info ratInfo = Entity.Spawn(ID.Rat, Vector3Int.FloorToInt(transform.position));
            if (ratInfo?.Machine is RatMachine rat)
                rat.Gnome = this;
        }
    }

    public override void OnUpdate()
    {
        UpdateRide();

        if (!IsCurrentState<DefaultState>()) return;

        if (Armed)
        {
            UpdateThrow();
            return;
        }

        if (Riding != null)
        {
            if (FindRobTarget() != null || FindDroppedItem() != null) return;
            Dismount();
        }

        if (TryFetchItem()) return;
        if (TryMount()) return;
        SetState<MobRoam>();
    }

    private void UpdateRide()
    {
        if (Riding == null) return;
        if (Riding.Info == null || Riding.Info.Destroyed)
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
            Dismount();
            SetState<MobRoam>();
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

    private PlayerInfo FindRobTarget() =>
        EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.CanBeRobbed);

    private void Dismount()
    {
        Riding = null;
        Info.IsGrounded = false;
        Info.CancelTarget();
    }

    private bool TryFetchItem()
    {
        ItemInfo item = FindDroppedItem();
        if (item == null) return false;

        Info.Target = item;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFetchItem>();
        return true;
    }

    private bool TryMount()
    {
        PlayerInfo player = FindRobTarget();
        if (player == null) return false;

        if (EntityScan.FindNearest(transform.position, MountRange, IsFreeRat)?.Machine is not RatMachine rat) return false;

        Riding = rat;
        GetModule<PathingModule>().SetTarget(PathingTarget.None);
        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private bool IsFreeRat(Info info) =>
        info.Machine is RatMachine rat && rat.Gnome == this && !rat.IsCarrying && !rat.IsRiding;

    /// <summary>The item a rat knocked out of a player's hand and dropped in the world.</summary>
    public static ItemInfo FindDroppedItem()
    {
        if (Save.Inst?.players == null) return null;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed) continue;
            if (player.DroppedItem is { Destroyed: false } item) return item;
        }
        return null;
    }

    public void PickUp(ItemInfo item)
    {
        Info.SetEquipment(item.item.Clone());
        item.Destroy();
        Info.CancelTarget();
    }

    /// <summary>Takes an item a rat carried over; the gnome throws it on its next turn.</summary>
    public void Receive(ItemSlot item) => Info.SetEquipment(item);
}
