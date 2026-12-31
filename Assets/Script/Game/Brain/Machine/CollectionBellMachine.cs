using UnityEngine;

[System.Serializable]
public class CollectionBellInfo : ContainerInfo
{
    public BellDropPhase Phase;
    public float Remaining;
    public bool FastAscent;

    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
    }
}

public class CollectionBellMachine : SummonBellMachine, IActionSecondaryInteract
{
    private const float SyncInterval = 0.25f;
    private const float MinDropSeconds = 7f;
    private const float MaxDropSeconds = 13f;

    private static readonly Color AnnouncementColor = new Color(1f, 0.86f, 0.45f);

    private static readonly ExplosionProjectileInfo LandingBang = new ExplosionProjectileInfo
    {
        Damage = 90,
        Radius = 5f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SpawnFireParticles = false,
        SplashParticle = Particles.HitDust,
        EnvironmentOnly = true,
        AffectsStructures = true,
        AffectsBells = false,
        BreaksBlocks = false,
        ShakeSpeed = LandShakeSpeed,
        ShakeStrength = LandShakeStrength,
        ShakeDuration = LandShakeDuration,
    };

    private readonly MobInfo _bangSource = CreateProjectileSource(HitboxType.All);

    private float _syncTimer;
    private float _dropDelay;

    private CollectionBellInfo Bell => (CollectionBellInfo)Info;
    protected override BellDropPhase Phase { get => Bell.Phase; set => Bell.Phase = value; }
    protected override bool FastAscent { get => Bell.FastAscent; set => Bell.FastAscent = value; }
    protected override float DropDelay => _dropDelay > 0f ? _dropDelay : (_dropDelay = DropDelayFromUid());
    protected override float DropDuration => 0.4f;
    protected override float RemainingSeconds => Bell.Remaining;
    protected override bool AllowsHostAdvance => !Dive.Resolved;

    public static Info CreateInfo() => new CollectionBellInfo
    {
        Health = 500,
        MaxHealth = 500,
        Loot = ID.Null,
        SfxHit = SfxID.HitMetal,
        SfxDestroy = SfxID.HitMetal,
        Storage = new Storage(18),
        SpawnsRubble = false,
        GlowOn = true,
    };

    public override void OnStart()
    {
        base.OnStart();
        AddState(new InContainerState { Storage = ((ContainerInfo)Info).Storage });
        CollectionBell.Register(Bell);
        _syncTimer = 0f;
    }

    public override void Unload()
    {
        CollectionBell.Unregister(Bell);
        base.Unload();
    }

    public void OnActionSecondary(Info info)
    {
        if (IsCurrentState<DefaultState>()) SetState<InContainerState>();
        else SetState<DefaultState>();
        SwingFromInteraction();
    }

    protected override void OnLandedHost()
    {
        Bell.Remaining = CollectionBell.CountdownSeconds;
        _syncTimer = 0f;
        BroadcastState();
    }

    protected override void OnFinishingAscent() => Dive.BankExtracted();

    protected override void UpdateLandedHost()
    {
        Bell.Remaining = Mathf.Max(0f, Bell.Remaining - Time.deltaTime);
        _syncTimer += Time.deltaTime;
        if (Bell.Remaining <= 0f)
        {
            Bell.FastAscent = false;
            _syncTimer = 0f;
            SetPhase(BellDropPhase.Ascending);
        }
        else if (_syncTimer >= SyncInterval)
        {
            _syncTimer = 0f;
            BroadcastState();
        }
    }

    protected override void OnPhaseEntered(BellDropPhase phase)
    {
        if (phase != BellDropPhase.Landed)
        {
            base.OnPhaseEntered(phase);
            return;
        }
        if (Helper.IsHost()) SpawnLandingBang();
        else base.OnPhaseEntered(phase);
        FloatingText.Say(Info, "Extraction bell active. Thirty seconds. Load cargo.", AnnouncementColor);
    }

    private float DropDelayFromUid()
    {
        uint hash = 2166136261;
        string uid = Info.uid;
        for (int i = 0; i < uid.Length; i++)
        {
            hash ^= uid[i];
            hash *= 16777619;
        }
        return Mathf.Lerp(MinDropSeconds, MaxDropSeconds, (hash & 0xFFFF) / 65535f);
    }

    private void SpawnLandingBang()
    {
        LandingBang.IgnoreUid = Info.uid;
        Projectile.Spawn(transform.position + Vector3.up * 0.4f, transform.position + Vector3.forward,
            LandingBang, HitboxType.All, _bangSource);
        LandingBang.IgnoreUid = null;
    }
}
