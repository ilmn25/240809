using UnityEngine;

public class MobAttackShoot : MobState
{ 

    public override void OnEnterState()
    {
        Item equipment = Info.Equipment?.Info;
        if (equipment?.ProjectileInfo == null || !RangedShot.Fire(Info))
        {
            Machine.SetState<DefaultState>();
            return;
        }

        Info.SpriteToolEffect.localPosition = Vector3.right * equipment.ProjectileOffset;
        MobAnim.Play(Info.Animator, MobAnim.ShootClip, equipment.Speed * ItemAffixes.SpeedOf(Info.Equipment.Modifier));

        Info.SpeedModifier = 0.3f;
    }

    public override void OnUpdateState()
    {
        if (MobAnim.IsDone(Info.Animator, MobAnim.ShootClip))
        {
            MobAnim.Idle(Info.Animator);
            Info.SpriteToolEffect.localPosition = Vector3.zero;
            Machine.SetState<DefaultState>();
        } 
    }

    public override void OnExitState()
    {
        Info.SpeedModifier = 1f;
    }
}