using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Spider enemy: fast, erratic hunter that periodically strafes while
/// closing in, then freezes to swing when in melee range. Spawned by SpiderNestMachine.</summary>
public class SpiderMachine : GroundMobMachine
{
    protected override bool UsesDoorBash => true;

    private readonly ProjectileInfo _biteProjectile = new ContactDamageProjectileInfo {
        Damage = 4,
        Knockback = 8,
        CritChance = 10,
        Radius = 0.7f,
    };

    /// <summary>Optional status effect applied by the bite. Subclasses (viper)
    /// override this to add their venom.</summary>
    protected virtual StatusEffect BiteHitEffect => null;

    private const float WebShotRange = 9f;
    private const float WebShotInterval = 3.5f;
    private const float WebShotInitialDelay = 1f;

    private static readonly ProjectileInfo WebShot = new WebProjectileInfo
    {
        Damage = 2,
        Knockback = 4,
        CritChance = 5,
        Radius = 0.35f,
        Speed = 12f,
        Gravity = -18f,
        LifeSpan = 300,
        Sprite = ID.SpiderWeb,
        Class = ProjectileClass.Ranged,
        HitEffect = StatusEffects.Webbed,
    };

    private int _strafeTimer;
    private int _webTimer;
    private int _websLaid;                 // how many webs this spider has laid
    private const int MaxWebs = 3;         // hard cap per spider
    private float _nextWebShot;

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 36,
            DistAttack = 2,
            DistAlert = 14,
            DistDisengage = 18,
            DistRoam = 5,
            DistStrafe = 3,
            SpeedGround = 5.5f,
            SpeedAir = 7,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobStrafe());
        AddState(new MobRoam());
        AddState(new MobEvade());
        AddState(new MobHit());
        _biteProjectile.HitEffect = BiteHitEffect;
        AddState(new MobAttackSwing(_biteProjectile));
        AddState(new MobLob(WebShot));
        AddState(new EquipSelectState());
        _nextWebShot = Time.time + WebShotInitialDelay;
    }

    /// <summary>Alerted by a web: head toward the player who stepped on it.</summary>
    public void Investigate(Info target)
    {
        if (Info.Target != null) return; // already hunting something
        Info.Target = target;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    public override void OnUpdate()
    {
        // Lay a web during the day only, up to a per-spider cap.
        bool isDay = !Environment.IsNight(Save.Inst.weather);
        if (Helper.IsHost() && isDay && _websLaid < MaxWebs && ++_webTimer >= 900 && Random.value < 0.4f)
        {
            _webTimer = 0;
            Vector3Int webPos = Vector3Int.FloorToInt(transform.position);
            if (World.GetBlock(webPos) == 0)
            {
                Entity.Spawn(ID.SpiderWeb, webPos);
                _websLaid++;
            }
        }

        // Spiders only hunt when alerted — stepping on/breaking a web calls
        // Investigate(), or being hit sets a target (EnemyInfo.OnHit). They do
        // NOT aggro on sight, so they stay docile until provoked. Siege spiders are
        // relentless and hunt the party down.
        if (!IsCurrentState<DefaultState>()) return;
        if (Info is EnemyInfo { Relentless: true }) UpdateAggro();

        if (Info.Target != null && Time.time >= _nextWebShot)
        {
            float distance = Vector3.Distance(Info.Target.position, transform.position);
            if (distance >= Info.DistAttack && distance <= WebShotRange)
            {
                _nextWebShot = Time.time + WebShotInterval;
                Info.AimPosition = Info.Target.position;
                SetState<MobLob>();
                return;
            }
        }

        // Erratic: dart sideways every so often while closing in.
        if (Info.Target != null && Info.PathingStatus != PathingStatus.Stuck &&
            Vector3.Distance(Info.Target.position, transform.position) >= Info.DistAttack)
        {
            if (++_strafeTimer > 90 && Random.value < 0.5f)
            {
                _strafeTimer = 0;
                SetState<MobStrafe>();
            }
            else
                SetState<MobChase>();
            return;
        }

        if (!EngageTarget()) RoamOrIdle();
    }
}