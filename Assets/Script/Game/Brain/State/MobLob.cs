using System.Collections;
using UnityEngine;

/// <summary>Telegraphed single arcing shot at the current target. Plants the mob while
/// it winds up and fires, then returns it to its normal brain.</summary>
class MobLob : MobState
{
    private const float TelegraphSpeed = 0.3f;

    private readonly ProjectileInfo _projectile;
    private readonly bool _aimAtFeet;
    private CoroutineTask _task;

    public MobLob(ProjectileInfo projectile, bool aimAtFeet = false)
    {
        _projectile = projectile;
        _aimAtFeet = aimAtFeet;
    }

    /// <summary>What to fire at the moment of release; null cancels the shot.</summary>
    protected virtual ProjectileInfo TakeShot() => _projectile;

    public override void OnEnterState()
    {
        Info.SpeedModifier = 0f;
        Info.Animator.speed = TelegraphSpeed;
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(Routine());
    }

    private IEnumerator Routine()
    {
        yield return MobAnim.Wait(Info.Animator, MobAnim.SwingTelegraphClip);
        Info.Animator.speed = 1f;
        yield return MobAnim.Wait(Info.Animator, MobAnim.SwingClip, Fire);
        yield return MobAnim.Wait(Info.Animator, MobAnim.SwingCooldownClip);
        Finish();
    }

    private void Fire()
    {
        if (Info.Target == null || Info.Target.Destroyed) return;

        ProjectileInfo shot = TakeShot();
        if (shot == null) return;

        Vector3 origin = Info.SpriteToolTrack.position;
        Vector3 destination = _aimAtFeet ? Info.Target.position : Info.Target.position + Vector3.up * MobInfo.AimBodyHeight;
        Projectile.Spawn(origin, destination, shot, Info.targetHitboxType, Info);
        Audio.PlaySFX(SfxID.Noise, origin);
    }

    private void Finish()
    {
        MobAnim.Idle(Info.Animator);
        Machine.SetState<DefaultState>();
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.SpeedModifier = 1f;
        MobAnim.Idle(Info.Animator);
    }
}
