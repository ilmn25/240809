/// <summary>Stationary reload for the turret — plays the reload animation in place
/// (no strafing/evading) before resuming fire.</summary>
public class TurretReloadState : MobState
{
    public override void OnEnterState()
    {
        MobAnim.Play(Info.Animator, MobAnim.ReloadClip, 1.2f);
        Audio.PlaySFX(Info.Equipment.Info.Sfx, Info.position);
    }

    public override void OnUpdateState()
    {
        if (MobAnim.IsDone(Info.Animator, MobAnim.ReloadClip))
        {
            Audio.PlaySFX(Info.Equipment.Info.Sfx, Info.position);
            MobAnim.Idle(Info.Animator);
            Machine.SetState<DefaultState>();
        }
    }
}
