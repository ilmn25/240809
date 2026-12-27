using System;

[System.Serializable]
public class FlowerMimicInfo : PassiveInfo
{
    public const float RevealRadius = 9f;

    [NonSerialized] public bool Revealed;

    public override void Initialize()
    {
        base.Initialize();
        KnockBackResistance = 0f;
    }

    public override bool OnHitInternal(Projectile projectile)
    {
        bool hit = base.OnHitInternal(projectile);
        if (hit && Health > 0 && Machine is FlowerMimicMachine mimic)
            mimic.BurrowAway();
        return hit;
    }

    protected override void OnHit(Projectile projectile)
    {
        if (Revealed) return;
        MobInfo attacker = projectile.SourceInfo;
        Wake(attacker);
        EntityScan.ForEach(position, RevealRadius,
            info => info is FlowerMimicInfo { Revealed: false },
            info => ((FlowerMimicInfo)info).Wake(attacker));
    }

    private void Wake(MobInfo attacker)
    {
        if (Revealed) return;
        Revealed = true;
        KnockBackResistance = 1f;
        HitboxType = HitboxType.Enemy;
        targetHitboxType = HitboxType.Player;
        MarkHostile();
        Target = attacker ?? EntityScan.FindNearestPlayer(position, DistAlert);
        PathingStatus = PathingStatus.Pending;
    }
}
