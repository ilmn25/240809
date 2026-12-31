using UnityEngine;

public enum BellDropPhase : byte { Idle, Dropping, Landed, Ascending }

public abstract class SummonBellMachine : BellMachine
{
    private const float DropHeight = 14f;
    private const float HoverHeight = 120f;
    private const float AscendDuration = 1.3f;
    private const float FastAscendDuration = 0.45f;
    private const float AscendHeight = 22f;
    protected const float LandShakeSpeed = 120f;
    protected const float LandShakeStrength = 0.55f;
    protected const float LandShakeDuration = 0.6f;
    private const float AscendShakeSpeed = 70f;
    private const float AscendShakeStrength = 0.3f;
    private const float AscendShakeDuration = 0.3f;
    private const float FastAscendShakeSpeed = 140f;
    private const float FastAscendShakeStrength = 0.65f;
    private const float FastAscendShakeDuration = 0.5f;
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

    private float _phaseTime;
    private BellDropPhase _seenPhase;

    protected abstract BellDropPhase Phase { get; set; }
    protected abstract bool FastAscent { get; set; }
    protected virtual float DropDelay => 0f;
    protected virtual float DropDuration => 0.9f;
    protected virtual float RemainingSeconds => 0f;
    protected virtual bool AllowsHostAdvance => true;
    protected float PhaseTime => _phaseTime;

    private float AscendDurationForPhase => FastAscent ? FastAscendDuration : AscendDuration;

    public override void OnStart()
    {
        base.OnStart();
        if (Phase == BellDropPhase.Idle) Phase = BellDropPhase.Dropping;
        _seenPhase = Phase;
        _phaseTime = 0f;
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost() || !AllowsHostAdvance) return;

        switch (Phase)
        {
            case BellDropPhase.Dropping:
                if (_phaseTime < DropDelay + DropDuration) return;
                Phase = BellDropPhase.Landed;
                OnLandedHost();
                break;

            case BellDropPhase.Landed:
                UpdateLandedHost();
                break;

            case BellDropPhase.Ascending:
                if (_phaseTime < AscendDurationForPhase) return;
                FinishAscent();
                break;
        }
    }

    public override void LateUpdate()
    {
        if (_seenPhase != Phase)
        {
            _seenPhase = Phase;
            _phaseTime = 0f;
            OnPhaseEntered(Phase);
        }
        _phaseTime += Time.deltaTime;
        base.LateUpdate();
    }

    public virtual void PullUp(bool fast)
    {
        if (Phase == BellDropPhase.Ascending) return;
        Phase = BellDropPhase.Ascending;
        FastAscent = fast;
        BroadcastState();
    }

    protected void SetPhase(BellDropPhase phase)
    {
        Phase = phase;
        BroadcastState();
    }

    protected void BroadcastState() => BellSync.Broadcast(Info, Phase, RemainingSeconds, FastAscent);

    protected override Vector3 SpriteOffset
    {
        get
        {
            switch (Phase)
            {
                case BellDropPhase.Dropping:
                    float fall = _phaseTime - DropDelay;
                    if (fall <= 0f) return new Vector3(0f, HoverHeight, 0f);
                    float drop = Mathf.Clamp01(fall / DropDuration);
                    return new Vector3(0f, DropHeight * (1f - drop * drop), 0f);
                case BellDropPhase.Ascending:
                    float rise = Mathf.Clamp01(_phaseTime / AscendDurationForPhase);
                    return new Vector3(0f, AscendHeight * rise * rise, 0f);
                default:
                    return Vector3.zero;
            }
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
                if (FastAscent)
                    ScreenShake.Shake(FastAscendShakeSpeed, FastAscendShakeStrength, FastAscendShakeDuration);
                else
                    ScreenShake.Shake(AscendShakeSpeed, AscendShakeStrength, AscendShakeDuration);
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
        LandingBang.IgnoreUid = Info.uid;
        Projectile.Spawn(transform.position + Vector3.up * 0.4f, transform.position + Vector3.forward,
            LandingBang, HitboxType.All, _bangSource);
        LandingBang.IgnoreUid = null;
    }

    private void FinishAscent()
    {
        OnFinishingAscent();
        if (World.IsInWorldBounds(Info.position))
            World.Inst[World.GetChunkCoordinate(Info.position)].StaticEntity.Remove(Info);
        Info.Destroy();
    }
}
