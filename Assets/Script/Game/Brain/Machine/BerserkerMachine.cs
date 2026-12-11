using UnityEngine;

public class BerserkerMachine : HostileMeleeMachine
{
    private const float EnrageSpeed = 1.35f;

    public override void OnUpdate()
    {
        if (Info is BerserkerInfo { Enraged: false } berserker &&
            Info.Health > 0 && Info.Health * 2 <= Info.HealthMax)
        {
            berserker.Enraged = true;
            Info.SpeedGround *= EnrageSpeed;
            Info.SpeedAir *= EnrageSpeed;
            Audio.PlaySFX(SfxID.Notification, transform.position);
            Particle.Create(transform.position + Vector3.up * 0.5f, Particles.Fire, true);
        }

        base.OnUpdate();
    }
}

[System.Serializable]
public class BerserkerInfo : EnemyInfo
{
    public bool Enraged;

    public override float AttackCooldownMultiplier => Enraged ? 1.6f : 1f;
    public override float KnockbackDealt => Enraged ? 1.4f : 1f;
}
