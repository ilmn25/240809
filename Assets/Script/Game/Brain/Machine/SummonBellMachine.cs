using UnityEngine;

public enum BellDropPhase : byte { Idle, Dropping, Landed, Ascending, Dip, Returning }

public abstract class SummonBellMachine : BellMachine
{
    private const float DropHeight = 14f;
    private const float HoverHeight = 120f;
    private const float AscendDuration = 1.3f;
    private const float AscendHeight = 22f;
    private const float DipTime = 0.3f;
    private const float DipDepth = -1f;
    protected const float LandShakeSpeed = 120f;
    protected const float LandShakeStrength = 0.55f;
    protected const float LandShakeDuration = 0.6f;
    private const float AscendShakeSpeed = 70f;
    private const float AscendShakeStrength = 0.3f;
    private const float AscendShakeDuration = 0.3f;
    private const float SlamPop = 0.45f;
    private const float SlamPopTime = 0.75f;
    private const float SlamSwayAngle = 16f;
    private const float SlamSwayTime = 0.65f;
    private const float SlamSwaySpeed = 20f;
    private const float BarkPop = 0.68f;
    private const float BarkPopTime = 0.55f;
    private const float BarkSwayAngle = 10f;
    private const float BarkSwayTime = 0.5f;
    private const float BarkSwaySpeed = 22f;

    private static readonly ExplosionProjectileInfo LandingBang = new ExplosionProjectileInfo
    {
        Damage = 200,
        Radius = 5f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SpawnFireParticles = false,
        SplashParticle = Particles.HitDust,
        EnvironmentOnly = true,
        AffectsStructures = true,
        AffectsNatural = true,
        AffectsBells = false,
        BreaksBlocks = false,
        ShakeSpeed = LandShakeSpeed,
        ShakeStrength = LandShakeStrength,
        ShakeDuration = LandShakeDuration,
    };

    private static readonly ExplosionProjectileInfo HubLandingBang = new ExplosionProjectileInfo
    {
        Radius = 5f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SpawnFireParticles = false,
        SplashParticle = Particles.HitDust,
        EnvironmentOnly = true,
        AffectsStructures = false,
        AffectsNatural = false,
        AffectsBells = false,
        BreaksBlocks = false,
        ShakeSpeed = LandShakeSpeed,
        ShakeStrength = LandShakeStrength,
        ShakeDuration = LandShakeDuration,
    };

    private readonly MobInfo _bangSource = CreateProjectileSource(HitboxType.All);

    private float _phaseTime;
    private float _pullFrom;
    private float _ascendFrom;
    private Collider _hitbox;
    private BellDropPhase _seenPhase;
    private bool _returnPreShake;

    protected abstract BellDropPhase Phase { get; set; }
    protected virtual float DropDelay => 0f;
    protected virtual float DropDuration => 0.9f;
    protected virtual float RemainingSeconds => 0f;
    protected float PhaseTime => _phaseTime;

    public override void OnStart()
    {
        base.OnStart();
        if (Phase == BellDropPhase.Idle) Phase = BellDropPhase.Dropping;
        _seenPhase = Phase;
        _phaseTime = 0f;
        _hitbox = GetComponent<Collider>();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost()) return;

        switch (Phase)
        {
            case BellDropPhase.Dropping:
                if (_phaseTime < DropDelay + DropDuration) return;
                Phase = BellDropPhase.Landed;
                SyncPhase();
                OnLandedHost();
                break;

            case BellDropPhase.Landed:
                UpdateLandedHost();
                break;

            case BellDropPhase.Dip:
                if (_phaseTime < DipTime) return;
                SetPhase(NextReturnPhase());
                break;

            case BellDropPhase.Returning:
                if (_phaseTime < ScreenShake.PreShakeDelay) return;
                SetPhase(BellDropPhase.Ascending);
                break;

            case BellDropPhase.Ascending:
                if (_phaseTime < AscendDuration) return;
                FinishAscent();
                break;
        }
    }

    public override void LateUpdate()
    {
        SyncPhase();
        _phaseTime += Time.deltaTime;
        if (_hitbox != null) _hitbox.enabled = Phase == BellDropPhase.Landed;
        base.LateUpdate();
    }

    public virtual void PullUp(bool preShake = true)
    {
        if (Phase is BellDropPhase.Ascending or BellDropPhase.Dip or BellDropPhase.Returning) return;
        _returnPreShake = preShake;
        SetPhase(Phase == BellDropPhase.Dropping ? BellDropPhase.Dip : NextReturnPhase());
    }

    private BellDropPhase NextReturnPhase() => _returnPreShake ? BellDropPhase.Returning : BellDropPhase.Ascending;

    protected void SetPhase(BellDropPhase phase)
    {
        Phase = phase;
        SyncPhase();
        BroadcastState();
    }

    private void SyncPhase()
    {
        if (_seenPhase == Phase) return;
        BellDropPhase previous = _seenPhase;
        if (Phase == BellDropPhase.Dip && previous == BellDropPhase.Dropping) _pullFrom = DroppingHeight;
        if (Phase == BellDropPhase.Returning && previous != BellDropPhase.Dip) _ascendFrom = 0f;
        if (Phase == BellDropPhase.Dip) _ascendFrom = DipDepth;
        _seenPhase = Phase;
        _phaseTime = 0f;
        OnPhaseEntered(Phase);
    }

    protected void BroadcastState() => BellSync.Broadcast(Info, Phase, RemainingSeconds);

    protected override Vector3 SpriteOffset
    {
        get
        {
            switch (Phase)
            {
                case BellDropPhase.Dropping:
                    return new Vector3(0f, DroppingHeight, 0f);
                case BellDropPhase.Dip:
                    float dip = Mathf.Clamp01(_phaseTime / DipTime);
                    return new Vector3(0f, Mathf.Lerp(_pullFrom, DipDepth, dip * dip), 0f);
                case BellDropPhase.Returning:
                    return new Vector3(0f, _ascendFrom, 0f);
                case BellDropPhase.Ascending:
                    float rise = Mathf.Clamp01(_phaseTime / AscendDuration);
                    return new Vector3(0f, Mathf.Lerp(_ascendFrom, AscendHeight, rise * rise), 0f);
                default:
                    return Vector3.zero;
            }
        }
    }

    private float DroppingHeight
    {
        get
        {
            float fall = _phaseTime - DropDelay;
            if (fall <= 0f) return HoverHeight;
            float drop = Mathf.Clamp01(fall / DropDuration);
            return DropHeight * (1f - drop * drop);
        }
    }

    protected virtual void OnPhaseEntered(BellDropPhase phase)
    {
        switch (phase)
        {
            case BellDropPhase.Landed:
                Bounce(SlamPop, SlamPopTime, SlamSwayAngle, SlamSwayTime, SlamSwaySpeed);
                if (Helper.IsHost()) SpawnLandingBang();
                else
                {
                    Audio.PlaySFX(SfxID.Thunder, transform.position);
                    ScreenShake.Shake(LandShakeSpeed, LandShakeStrength, LandShakeDuration);
                }
                break;

            case BellDropPhase.Ascending:
                Audio.PlaySFX(SfxID.Thunder, transform.position);
                ScreenShake.Shake(AscendShakeSpeed, AscendShakeStrength, AscendShakeDuration);
                break;

            case BellDropPhase.Returning:
                ScreenShake.PreShake();
                break;
        }
    }

    protected abstract void OnLandedHost();
    protected abstract void UpdateLandedHost();

    protected virtual void OnFinishingAscent() { }

    protected void Bark(string text, Color color)
    {
        FloatingText.Say(Info, text, color);
        Bounce(BarkPop, BarkPopTime, BarkSwayAngle, BarkSwayTime, BarkSwaySpeed);
    }

    private void SpawnLandingBang()
    {
        ExplosionProjectileInfo bang = World.IsHub ? HubLandingBang : LandingBang;
        bang.IgnoreUid = Info.uid;
        Projectile.Spawn(transform.position + Vector3.up * 0.4f, transform.position + Vector3.forward,
            bang, HitboxType.All, _bangSource);
        bang.IgnoreUid = null;
    }

    private void FinishAscent()
    {
        OnFinishingAscent();
        if (World.IsInWorldBounds(Info.position))
            World.Inst[World.GetChunkCoordinate(Info.position)].StaticEntity.Remove(Info);
        Info.Destroy();
    }
}
