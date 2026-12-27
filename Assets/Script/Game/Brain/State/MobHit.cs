using System.Collections;
using UnityEngine;

class MobHit : MobState {

    public MobHit() { updateMode = global::Module.UpdateMode.Everyone; }
    private CoroutineTask _task;
    private const float HitSpeed = 3f;
    
    public override void OnEnterState()
    { 
        _task?.Stop();
        _task = null;
        Info.Animator.speed = HitSpeed;
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(HitRoutine());
    }
    
    private IEnumerator HitRoutine()
    {
        yield return MobAnim.Wait(Info.Animator, MobAnim.HitClip);
        MobAnim.Idle(Info.Animator);
        Machine.SetState<DefaultState>();
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        MobAnim.Idle(Info.Animator);
    }
}