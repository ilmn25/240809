using System.Collections;
using UnityEngine;

/// <summary>Harpy talon grab: telegraph then swing. A player still in reach on the
/// swing is latched onto and lifted; getting hit during the wind-up staggers the harpy
/// into MobHit, which cancels the grab.</summary>
class MobHarpyGrab : MobState
{
    private const float GrabRange = 2.4f;

    public MobHarpyGrab() { updateMode = global::Module.UpdateMode.Everyone; }

    private CoroutineTask _task;

    public override void OnEnterState()
    {
        _task?.Stop();
        _task = null;
        Info.Animator.speed = 0.3f;
        Info.SpeedModifier = 0f;
        Info.Velocity = Vector3.zero;
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(GrabRoutine());
    }

    private IEnumerator GrabRoutine()
    {
        yield return MobAnim.Wait(Info.Animator, MobAnim.SwingTelegraphClip);
        Info.Animator.speed = 1f;
        yield return MobAnim.Wait(Info.Animator, MobAnim.SwingClip, TryGrab);
        Audio.PlaySFX(SfxID.HitMob, Info.position);
        if (!Machine.IsCurrentState<MobHarpyGrab>()) yield break;
        MobAnim.Idle(Info.Animator);
        Machine.SetState<DefaultState>();
    }

    private void TryGrab()
    {
        if (Info.Target is not PlayerInfo victim) return;
        if (Vector3.Distance(victim.position, Machine.transform.position) > GrabRange) return;
        if (Machine is ILatcher latcher)
            latcher.Latch(victim);
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.SpeedModifier = 1f;
        MobAnim.Idle(Info.Animator);
    }
}
