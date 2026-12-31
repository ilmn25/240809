using UnityEngine;

public enum CollectionBellPhase : byte { Idle, Dropping, Landed, Ascending }

[System.Serializable]
public class CollectionBellInfo : ContainerInfo
{
    public CollectionBellPhase Phase;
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

public class CollectionBellMachine : BellMachine, IActionSecondaryInteract
{
    private const float DropDuration = 0.9f;
    private const float DropHeight = 14f;
    private const float AscendDuration = 1.3f;
    private const float FastAscendDuration = 0.45f;
    private const float AscendHeight = 22f;
    private const float HubLowerDuration = 1.6f;
    private const float HubLowerHeight = 8f;
    private const float SyncInterval = 0.25f;
    private const float LandShakeSpeed = 120f;
    private const float LandShakeStrength = 0.55f;
    private const float LandShakeDuration = 0.6f;
    private const float AscendShakeSpeed = 70f;
    private const float AscendShakeStrength = 0.3f;
    private const float AscendShakeDuration = 0.3f;
    private const float FastAscendShakeSpeed = 140f;
    private const float FastAscendShakeStrength = 0.65f;
    private const float FastAscendShakeDuration = 0.5f;

    private static readonly ExplosionProjectileInfo LandingBang = new ExplosionProjectileInfo
    {
        Damage = 90,
        Radius = 5f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SpawnFireParticles = false,
        SplashParticle = Particles.HitDust,
        EnvironmentOnly = true,
        BreaksBlocks = true,
        ShakeSpeed = LandShakeSpeed,
        ShakeStrength = LandShakeStrength,
        ShakeDuration = LandShakeDuration,
    };

    private readonly MobInfo _bangSource = CreateProjectileSource(HitboxType.All);

    private float _phaseTime;
    private float _syncTimer;
    private float _lowerTime;
    private CollectionBellPhase _seenPhase;

    private CollectionBellInfo Bell => (CollectionBellInfo)Info;
    private float AscendDurationForPhase => Bell.FastAscent ? FastAscendDuration : AscendDuration;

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
        if (!World.IsHub && Bell.Phase == CollectionBellPhase.Idle)
            Bell.Phase = CollectionBellPhase.Dropping;
        _seenPhase = Bell.Phase;
        _phaseTime = 0f;
        _syncTimer = 0f;
        _lowerTime = 0f;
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

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost() || World.IsHub || Dive.Resolved) return;

        switch (Bell.Phase)
        {
            case CollectionBellPhase.Dropping:
                if (_phaseTime < DropDuration) break;
                Bell.Phase = CollectionBellPhase.Landed;
                Bell.Remaining = CollectionBell.CountdownSeconds;
                _syncTimer = 0f;
                CollectionBellSync.Broadcast(Bell);
                break;

            case CollectionBellPhase.Landed:
                Bell.Remaining = Mathf.Max(0f, Bell.Remaining - Time.deltaTime);
                _syncTimer += Time.deltaTime;
                if (Bell.Remaining <= 0f)
                {
                    Bell.Phase = CollectionBellPhase.Ascending;
                    Bell.FastAscent = false;
                    _syncTimer = 0f;
                    CollectionBellSync.Broadcast(Bell);
                }
                else if (_syncTimer >= SyncInterval)
                {
                    _syncTimer = 0f;
                    CollectionBellSync.Broadcast(Bell);
                }
                break;

            case CollectionBellPhase.Ascending:
                if (_phaseTime < AscendDurationForPhase) break;
                FinishAscent();
                break;
        }
    }

    public override void LateUpdate()
    {
        if (_seenPhase != Bell.Phase)
        {
            _seenPhase = Bell.Phase;
            _phaseTime = 0f;
            OnPhaseEntered(Bell.Phase);
        }
        _phaseTime += Time.deltaTime;
        if (World.IsHub && Bell.Phase == CollectionBellPhase.Idle && _lowerTime < HubLowerDuration)
            _lowerTime += Time.deltaTime;
        base.LateUpdate();
    }

    public void PullUp(bool fast)
    {
        if (Bell.Phase == CollectionBellPhase.Ascending) return;
        Bell.Phase = CollectionBellPhase.Ascending;
        Bell.FastAscent = fast;
        CollectionBellSync.Broadcast(Bell);
    }

    protected override Vector3 SpriteOffset
    {
        get
        {
            if (World.IsHub && Bell.Phase == CollectionBellPhase.Idle)
                return new Vector3(0f, HubLowerHeight * (1f - Mathf.Clamp01(_lowerTime / HubLowerDuration)), 0f);

            switch (Bell.Phase)
            {
                case CollectionBellPhase.Dropping:
                    float drop = Mathf.Clamp01(_phaseTime / DropDuration);
                    return new Vector3(0f, DropHeight * (1f - drop * drop), 0f);
                case CollectionBellPhase.Ascending:
                    float rise = Mathf.Clamp01(_phaseTime / AscendDurationForPhase);
                    return new Vector3(0f, AscendHeight * rise * rise, 0f);
                default:
                    return Vector3.zero;
            }
        }
    }

    private void OnPhaseEntered(CollectionBellPhase phase)
    {
        switch (phase)
        {
            case CollectionBellPhase.Landed:
                if (Helper.IsHost())
                {
                    LandingBang.IgnoreUid = Info.uid;
                    Projectile.Spawn(transform.position + Vector3.up * 0.4f, transform.position + Vector3.forward,
                        LandingBang, HitboxType.All, _bangSource);
                    LandingBang.IgnoreUid = null;
                }
                else
                {
                    Audio.PlaySFX(SfxID.Thunder, transform.position);
                    ScreenShake.Shake(LandShakeSpeed, LandShakeStrength, LandShakeDuration);
                }
                break;

            case CollectionBellPhase.Ascending:
                Audio.PlaySFX(SfxID.Thunder, transform.position);
                if (Bell.FastAscent)
                    ScreenShake.Shake(FastAscendShakeSpeed, FastAscendShakeStrength, FastAscendShakeDuration);
                else
                    ScreenShake.Shake(AscendShakeSpeed, AscendShakeStrength, AscendShakeDuration);
                break;
        }
    }

    private void FinishAscent()
    {
        Dive.BankExtracted();
        if (World.IsInWorldBounds(Info.position))
            World.Inst[World.GetChunkCoordinate(Info.position)].StaticEntity.Remove(Info);
        Info.Destroy();
    }
}
