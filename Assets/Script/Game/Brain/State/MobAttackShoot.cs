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
        Info.Animator.speed = equipment.Speed * ItemAffixes.SpeedOf(Info.Equipment.Modifier);
        Info.Animator.Play("EquipShoot", 0, 0f);

        Info.SpeedModifier = 0.3f;
    }

    public override void OnUpdateState()
    {
        if (Info.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
        {
            Info.Animator.speed = 1f;
            Info.Animator.Play("EquipIdle", 0, 0f);
            Info.SpriteToolEffect.localPosition = Vector3.zero;
            Machine.SetState<DefaultState>();
        } 
    }

    public override void OnExitState()
    {
        Info.SpeedModifier = 1f;
    }
}