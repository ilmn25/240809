using System;

[System.Serializable]
public class PassiveInfo : MobInfo
{
    /// <summary>The baseline info for a friendly NPC — a trader, the guide, a rescued person:
    /// tough enough to survive a stray hit and roaming a short leash. Callers add their own
    /// sprite or combat reach on top.</summary>
    public static T CreateNpc<T>() where T : PassiveInfo, new() => new T
    {
        HealthMax = 100,
        SpeedGround = 5,
        SpeedAir = 6,
        DistRoam = 3,
        IsNPC = true,
        targetHitboxType = HitboxType.Enemy,
    };

    public static PassiveInfo CreateNpc() => CreateNpc<PassiveInfo>();

    public override void Initialize()
    {
        base.Initialize();
        Health = HealthMax;
        HitboxType = HitboxType.Passive;
        // NPCs set Enemy in CreateNpc; docile animals default to attacking players.
        if (targetHitboxType == HitboxType.Friendly)
            targetHitboxType = HitboxType.Player;
        ActionType = IActionType.Hit;
    }

    protected override void OnUpdate()
    {
        base.OnUpdate();
        FaceTarget = Target != null;
        SpeedTarget = IsGrounded ? SpeedGround : SpeedAir;
        SpeedTarget *= EffectiveSpeedModifier;
        if (Health <= 0)
        {
            if (Machine.IsInteracting)
                Machine.SetState<DefaultState>();
            Loot.Gettable(((EntityMachine)Machine).Info.id).Spawn(Machine.transform.position);
            Xp.Passive(Machine.transform.position, HealthMax);
            SpriteDebris.Spawn(SpriteCharRenderer);
            Destroy();
            Audio.PlaySFX(DeathSfx, Machine.transform.position);
        }
    }

    protected override void OnHit(Projectile projectile)
    {
        if (Machine.IsInteracting) return;
        Retaliate(projectile);
    }
}
