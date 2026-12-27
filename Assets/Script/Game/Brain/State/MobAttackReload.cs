using UnityEngine;
using Random = UnityEngine.Random;

class MobAttackReload : MobState {

    public override void OnEnterState()
    {
        switch (Random.Range(1, 4))
        {
            case 1:
                Module<PathingModule>().SetTarget(PathingTarget.Strafe); 
                break;
            case 2:
                Module<PathingModule>().SetTarget(PathingTarget.Evade); 
                break;
            case 3:
                Module<PathingModule>().SetTarget(PathingTarget.Roam); 
                break;
        }
        
        MobAnim.Play(Info.Animator, MobAnim.ReloadClip, 1.2f);
        Audio.PlaySFX(Info.Equipment.Info.Sfx, Info.position);
    }
        
    public override void OnUpdateState() {
        if (MobAnim.IsDone(Info.Animator, MobAnim.ReloadClip))
        {
            Audio.PlaySFX(Info.Equipment.Info.Sfx, Info.position);
            MobAnim.Idle(Info.Animator);
            Machine.SetState<DefaultState>();
        } 
    }
}