using System.Collections;
using UnityEngine;

/// <summary>Telegraphed single arcing shot at the current target. Plants the mob while
/// it winds up and fires, then returns it to its normal brain.</summary>
class MobLob : MobState
{
    private const float TelegraphTime = 0.45f;
    private const float SwingTimeout = 0.6f;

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
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipSwingTelegraph", 0, 0f);
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(Routine());
    }

    private IEnumerator Routine()
    {
        yield return new WaitForSeconds(TelegraphTime);
        Fire();
        yield return WaitSwing();
        Finish();
    }

    private IEnumerator WaitSwing()
    {
        yield return null;
        float remaining = SwingTimeout;
        AnimatorStateInfo state = Info.Animator.GetCurrentAnimatorStateInfo(0);
        while (remaining > 0f && (!state.IsName("EquipSwing") || state.normalizedTime < 1f))
        {
            remaining -= Time.deltaTime;
            yield return null;
            state = Info.Animator.GetCurrentAnimatorStateInfo(0);
        }
    }

    private void Fire()
    {
        if (Info.Target == null || Info.Target.Destroyed) return;

        ProjectileInfo shot = TakeShot();
        if (shot == null) return;

        Vector3 origin = Info.SpriteToolTrack.position;
        Vector3 destination = _aimAtFeet ? Info.Target.position : Info.Target.position + Vector3.up * MobInfo.AimBodyHeight;
        Info.Animator.Play("EquipSwing", 0, 0f);
        Projectile.Spawn(origin, destination, shot, Info.targetHitboxType, Info);
        Audio.PlaySFX(SfxID.Noise, origin);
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
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipIdle", 0, 0f);
    }
}
