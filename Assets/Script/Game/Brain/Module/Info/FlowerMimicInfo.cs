using System;

[System.Serializable]
public class FlowerMimicInfo : PassiveInfo
{
    public const float RevealRadius = 9f;

    [NonSerialized] public bool Revealed;

    protected override void OnHit(Projectile projectile)
    {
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
        HitboxType = HitboxType.Enemy;
        targetHitboxType = HitboxType.Player;
        MarkHostile();
        Target = attacker ?? EntityScan.FindNearestPlayer(position, DistAlert);
        PathingStatus = PathingStatus.Pending;
    }
}
