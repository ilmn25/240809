using UnityEngine;

/// <summary>Rat brain: bites players (disarming the item in hand) and fetches loose items
/// for the gnome it follows. Binds to the nearest gnome by itself and works as that gnome's
/// mount when ridden; without a gnome it hunts on its own.</summary>
public class RatMachine : GroundMobMachine, IItemThief, IItemFetcher
{
    private const int FleeDistance = 30;
    private const float DisarmChance = 0.35f;
    private const float DeliverDistance = 2.5f;
    private const float BindRange = 20f;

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
        return new RatInfo()
        {
            HealthMax = 10,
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

        Gnome = null;
        _carried = null;

        AddMobStates(new MobAttackSwing(BiteProjectile));
        AddState(new MobFetchItem());
    }

    public override void OnUpdate()
    {
        if (!IsCurrentState<DefaultState>())
            return;

        if (Gnome == null || Gnome.Info == null || Gnome.Info.Destroyed)
            Gnome = FindGnome();

        if (TryDeliver()) return;
        if (TryFetch()) return;

        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position,
            Gnome != null ? Gnome.Info.DistAlert : Info.DistAlert, p => p.Health > 0);
        if (player != null)
        {
            AttackOrChase(player);
            return;
        }

        if (Gnome == null || IsRiding)
        {
            SetState<MobRoam>();
            return;
        }

        FollowGnome();
    }

    private GnomeMachine FindGnome() =>
        EntityScan.FindNearest(transform.position, BindRange,
            info => info is GnomeInfo { Destroyed: false })?.Machine as GnomeMachine;

    private bool TryDeliver()
    {
        if (Gnome == null || !IsCarrying || Gnome.Armed) return false;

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
        if (Gnome == null || IsCarrying || Gnome.Armed) return false;

        ItemInfo item = GnomeMachine.FindLooseItem(transform.position);
        if (item == null) return false;

        Info.Target = item;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFetchItem>();
        return true;
    }

    private void AttackOrChase(PlayerInfo player)
    {
        if (Vector3.Distance(player.position, transform.position) < Info.DistAttack)
        {
            Info.Target = player;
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

/// <summary>The mount is the exposed body of the pair: a hit on a ridden rat lands on the
/// gnome riding it too, so the gnome cannot keep remounting unharmed.</summary>
[System.Serializable]
public class RatInfo : EnemyInfo
{
    public override bool OnHitInternal(Projectile projectile)
    {
        bool hit = base.OnHitInternal(projectile);
        if (hit && Machine is RatMachine { Gnome: { } gnome } rat && rat.IsRiding)
            gnome.Info.ApplyHit(projectile);
        return hit;
    }
}
