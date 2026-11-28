using UnityEngine;

public class RatMachine : GroundMobMachine, IItemThief
{
    private const int FleeDistance = 30;
    private const float DisarmChance = 0.35f;

    public GnomeMachine Gnome;

    public float DropChance => DisarmChance;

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

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackSwing(BiteProjectile));
        AddState(new EquipSelectState());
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

        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert, p => p.CanBeRobbed);
        if (player == null)
        {
            FollowGnome();
            return;
        }

        if (Vector3.Distance(player.position, transform.position) < Info.DistAttack)
        {
            Info.AimPosition = player.position;
            SetState<MobAttackSwing>();
            return;
        }

        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    private void FollowGnome()
    {
        if (Vector3.Distance(Gnome.transform.position, transform.position) <= Info.DistAttack)
            return;
        Info.Target = Gnome.Info;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }
}
