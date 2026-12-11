using System.Collections;
using UnityEngine;

/// <summary>Telegraphed single arcing shot at the current target. Plants the mob while
/// it winds up and fires, then returns it to its normal brain.</summary>
class MobLob : MobState
{
    private const float TelegraphTime = 0.45f;
    private const float RecoverTime = 0.3f;

    private readonly ProjectileInfo _projectile;
    private CoroutineTask _task;

    public MobLob(ProjectileInfo projectile)
    {
        _projectile = projectile;
    }

    public override void OnEnterState()
    {
        Info.SpeedModifier = 0f;
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipShoot", 0, 0f);
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(Routine());
    }

    private IEnumerator Routine()
    {
        yield return new WaitForSeconds(TelegraphTime);
        Fire();
        yield return new WaitForSeconds(RecoverTime);
        Finish();
    }

    private void Fire()
    {
        if (Info.Target == null || Info.Target.Destroyed) return;

        Vector3 origin = Info.SpriteToolTrack.position;
        Vector3 destination = Info.Target.position + Vector3.up * MobInfo.AimBodyHeight;
        Projectile.Spawn(origin, destination, _projectile, Info.targetHitboxType, Info);
        Audio.PlaySFX(SfxID.Noise, origin);
        Particle.Create(origin, Particles.Fire, false);
    }

    private void Finish()
    {
        Info.Animator.Play("EquipIdle", 0, 0f);
        Machine.SetState<DefaultState>();
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.SpeedModifier = 1f;
    }
}
