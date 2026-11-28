using UnityEngine;

public class GnomeMachine : GroundMobMachine
{
    private const int FollowDistance = 6;
    private const int RatCount = 3;
    private const int EscapeDistance = 30;

    private static readonly ProjectileInfo ClawProjectile = new ContactDamageProjectileInfo
    {
        Damage = 1,
        Knockback = 4,
        Radius = 0.8f,
    };

    private bool Armed => Info.Equipment != null;

    public static Info CreateInfo()
    {
        return new GnomeInfo()
        {
            HealthMax = 5,
            DistAttack = 1,
            DistAlert = 16,
            DistDisengage = EscapeDistance,
            DistEscape = EscapeDistance,
            DistRoam = 4,
            SpeedGround = 7,
            SpeedAir = 8,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobStalk(FollowDistance));
        AddState(new MobStealItem());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackSwing(ClawProjectile));
        AddState(new EquipSelectState());

        for (int i = 0; i < RatCount; i++)
        {
            Info ratInfo = Entity.Spawn(ID.Rat, Vector3Int.FloorToInt(transform.position));
            if (ratInfo?.Machine is RatMachine rat)
                rat.Gnome = this;
        }
    }

    public override void OnUpdate()
    {
        if (!IsCurrentState<DefaultState>())
            return;

        ItemInfo dropped = FindDroppedItem();
        if (dropped != null)
        {
            Info.Target = dropped;
            Info.PathingStatus = PathingStatus.Pending;
            SetState<MobStealItem>();
            return;
        }

        PlayerInfo player = Armed
            ? EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.Health > 0)
            : EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.CanBeRobbed);

        if (player == null)
        {
            SetState<MobRoam>();
            return;
        }

        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;

        if (Armed)
            EngageTarget();
        else if (Vector3.Distance(player.position, transform.position) > FollowDistance)
            SetState<MobStalk>();
        else
            SetState<MobRoam>();
    }

    private static ItemInfo FindDroppedItem()
    {
        if (Save.Inst?.players == null) return null;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed) continue;
            if (player.DroppedItem is { Destroyed: false } item) return item;
        }
        return null;
    }

    private void Steal(ItemInfo item)
    {
        if (Info is not GnomeInfo gnome || gnome.Stolen == null) return;
        Info.SetEquipment(new ItemSlot { ID = item.item.ID, Stack = item.item.Stack });
        gnome.Stolen.CreateAndAddItem(item.item.ID, item.item.Stack);
        item.Destroy();
    }

    public void Grab()
    {
        if (Info.Target is not ItemInfo item || item.Destroyed) return;
        Steal(item);
        Info.CancelTarget();
        SetState<DefaultState>();
    }
}
