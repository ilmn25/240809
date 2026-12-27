using UnityEngine;
using Random = UnityEngine.Random;

public class FlowerMimicMachine : GroundMobMachine
{
    private const float DisguiseScale = 1.16f;
    private const float FireCooldown = 1.5f;
    private const float InitialCooldown = 0.4f;
    private const float MaxRange = 13f;
    private const float ReburrowDelay = 1.8f;
    private const float BurrowSpeed = 1.4f;
    private const int ShotsPerBurrow = 2;

    private static readonly ID[] Ammo =
    {
        ID.Mud, ID.Mud, ID.CornSeed, ID.PumpkinSeed, ID.Orchids, ID.Tulips, ID.Daisies,
    };

    private sealed class SeedLob : MobLob
    {
        public SeedLob() : base(null, aimAtFeet: true) { }

        protected override ProjectileInfo TakeShot() =>
            new ThrownItemProjectileInfo(new ItemSlot(Ammo[Random.Range(0, Ammo.Length)]));
    }

    private FlowerMimicInfo Mimic => (FlowerMimicInfo)Info;

    private float _cooldown;
    private bool _holding;
    private int _shots;
    private float _burrowAt;

    public static Info CreateInfo()
    {
        return new FlowerMimicInfo()
        {
            HealthMax = 12,
            DistAttack = 2,
            DistAlert = 12,
            DistDisengage = 20,
            DistRoam = 2,
            SpeedGround = 5,
            SpeedAir = 6,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnStart()
    {
        ApplyDisguise();
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new SeedLob());
        AddState(new MobBurrow(speed: BurrowSpeed));
        AddState(new EquipSelectState());
        _cooldown = InitialCooldown;
    }

    private void ApplyDisguise()
    {
        int hash = 0;
        foreach (char c in Info.uid) hash = hash * 31 + c;
        Info.CharSprite = Mathf.Abs(hash % 3) switch
        {
            0 => ID.Orchids,
            1 => ID.Tulips,
            _ => ID.Daisies,
        };
        Info.SpriteCharRenderer.sprite = Cache.LoadSprite("Sprite/" + Info.CharSprite);
        Info.Sprite.localScale = Vector3.one * DisguiseScale;
    }

    public override void OnUpdate()
    {
        if (!Mimic.Revealed) return;

        UpdateAggro();
        if (!IsCurrentState<DefaultState>() && !IsCurrentState<MobChase>()) return;

        if (Info.Target == null)
        {
            _holding = false;
            _burrowAt = 0f;
            if (IsCurrentState<DefaultState>()) RoamOrIdle();
            return;
        }

        if (_burrowAt > 0f && Time.time >= _burrowAt && IsCurrentState<DefaultState>())
        {
            BurrowAway();
            return;
        }

        if (Vector3.Distance(Info.Target.position, transform.position) > MaxRange)
        {
            _holding = false;
            if (IsCurrentState<DefaultState>()) SetState<MobChase>();
            return;
        }

        if (!_holding)
        {
            _holding = true;
            if (!IsCurrentState<DefaultState>()) SetState<DefaultState>();
            GetModule<PathingModule>().SetTarget(PathingTarget.None);
            Info.Direction = Vector3.zero;
        }

        _cooldown -= Time.deltaTime;
        if (_cooldown <= 0f && _burrowAt <= 0f)
        {
            _cooldown = FireCooldown;
            if (++_shots >= ShotsPerBurrow)
            {
                _shots = 0;
                _burrowAt = Time.time + ReburrowDelay;
            }
            SetState<SeedLob>();
        }
    }

    public void BurrowAway()
    {
        if (Info.Burrowing) return;
        _holding = false;
        _shots = 0;
        _burrowAt = 0f;
        SetState<MobBurrow>();
    }
}
