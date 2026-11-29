using UnityEngine;

class MobAttackThrow : MobAttackThrust
{
    protected override Vector3 ToolEffectPosition => Vector3.right * Info.Equipment.Info.ProjectileOffset;
    protected override bool SpendsSwingStamina => false;

    public override void OnEnterState()
    {
        Item weapon = Info.Equipment?.Info;
        if (weapon?.ProjectileInfo == null ||
            (Info is PlayerInfo player && !AmmoRegistry.CanPay(weapon.ID, weapon.ProjectileInfo, player.Storage)))
        {
            Machine.SetState<DefaultState>();
            return;
        }

        base.OnEnterState();
    }

    protected override void Attack() => RangedShot.Fire(Info, playSfx: false);
}
