using UnityEngine;

public abstract class SuicideBomberMachine : GroundMobMachine
{
    private const float TriggerRange = 2.4f;
    private const float FuseSeconds = 1.6f;

    protected abstract ExplosionProjectileInfo Blast { get; }

    protected virtual float TriggerDistance => TriggerRange;

    protected virtual float FuseDuration => FuseSeconds;

    private float _fuse;
    private bool _armed;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        _armed = false;
        _fuse = 0f;
    }

    public override void OnUpdate()
    {
        if (Info.Health <= 0) return;

        if (_armed)
        {
            Halt();
            _fuse -= Time.deltaTime;
            if (_fuse <= 0f) Detonate();
            return;
        }

        UpdateAggro();

        if (Info.Target != null &&
            Vector3.Distance(Info.Target.position, transform.position) <= TriggerDistance)
        {
            Arm();
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        if (Info.Target != null) SetState<MobChase>();
        else RoamOrIdle();
    }

    private void Arm()
    {
        _armed = true;
        _fuse = FuseDuration;
        Halt();
        Audio.PlaySFX(SfxID.Notification, transform.position);
    }

    private void Halt()
    {
        Info.PathingStatus = PathingStatus.Reached;
        Info.Direction = Vector3.zero;
        if (!IsCurrentState<DefaultState>()) SetState<DefaultState>();
    }

    private void Detonate()
    {
        if (Info.Health <= 0) return;
        Projectile.Spawn(transform.position, transform.position + Vector3.up, Blast, HitboxType.All, Info);
        Particle.Create(transform.position + Vector3.up * 0.5f, Particles.Smoke, true);
        Info.Health = 0;
    }
}
