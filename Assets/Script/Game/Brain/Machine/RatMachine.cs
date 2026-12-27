using UnityEngine;

/// <summary>Rat brain: bites players (disarming the item in hand), carries the dropped
/// item to the gnome for the gnome to throw, and works as the gnome's mount when ridden.</summary>
public class RatMachine : GroundMobMachine, IItemThief, IItemFetcher
{
    private const int FleeDistance = 30;
    private const float DisarmChance = 0.35f;
    private const float DeliverDistance = 2.5f;

    public GnomeMachine Gnome;

    private ItemSlot _carried;

    public float DropChance => DisarmChance;

    public bool IsCarrying => _carried is { Stack: > 0 };

    public bool IsRiding => Gnome != null && Gnome.Riding == this;

    private static readonly ProjectileInfo BiteProjectile = new ContactDamageProjectileInfo {
        Damage = 1,
        Knockback = 5,
        CritChance = 10,
        Radius = 0.8f,
    };

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 5,
            DistAttack = 2,
            DistAlert = 12,
            DistDisengage = FleeDistance,
            DistEscape = FleeDistance,
            DistRoam = 4,
            SpeedGround = 9,
            SpeedAir = 10,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddMobStates(new MobAttackSwing(BiteProjectile));
        AddState(new MobFetchItem());
    }

    public override void OnUpdate()
    {
        if (Gnome == null || Gnome.Info == null || Gnome.Info.Destroyed)
        {
            Info.Destroy();
            return;
        }

        if (!IsCurrentState<DefaultState>())
            return;

        if (TryDeliver()) return;
        if (TryFetch()) return;

        if (IsRiding)
            UpdateRiding();
        else
            UpdateLoose();
    }

    private bool TryDeliver()
    {
        if (!IsCarrying || Gnome.Armed) return false;

        if (!IsRiding && Vector3.Distance(Gnome.transform.position, transform.position) > DeliverDistance)
        {
            Chase(Gnome.Info);
            return true;
        }

        Gnome.Receive(_carried);
        _carried = null;
        return true;
    }

    private bool TryFetch()
    {
        if (IsCarrying || Gnome.Armed) return false;

        ItemInfo item = GnomeMachine.FindDroppedItem();
        if (item == null) return false;

        Info.Target = item;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFetchItem>();
        return true;
    }

    private void UpdateRiding()
    {
        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Gnome.Info.DistAlert, p => p.Health > 0);
        if (player != null)
            AttackOrChase(player);
    }

    private void UpdateLoose()
    {
        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.Health > 0);
        if (player == null)
        {
            FollowGnome();
            return;
        }

        AttackOrChase(player);
    }

    private void AttackOrChase(PlayerInfo player)
    {
        Info.Target = player;
        if (Vector3.Distance(player.position, transform.position) < Info.DistAttack)
        {
            Info.AimPosition = player.position;
            SetState<MobAttackSwing>();
            return;
        }

        Chase(player);
    }

    private void Chase(Info target)
    {
        Info.Target = target;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    private void FollowGnome()
    {
        if (Vector3.Distance(Gnome.transform.position, transform.position) <= Info.DistAttack)
            return;
        Chase(Gnome.Info);
    }

    public void PickUp(ItemInfo item)
    {
        _carried = item.item.Clone();
        item.Destroy();
        Info.CancelTarget();
    }
}
