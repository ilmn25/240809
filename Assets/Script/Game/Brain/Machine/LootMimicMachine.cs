using System;
using UnityEngine;

/// <summary>An enemy disguised as a dropped item. It sits still and draws nothing until a
/// player walks close enough to pick it up, then it shows its teeth.</summary>
public class LootMimicMachine : HostileMeleeMachine
{
    private const float AmbushRadius = 2.4f;

    private LootMimicInfo Mimic => (LootMimicInfo)Info;

    public static Info CreateInfo()
    {
        return new LootMimicInfo()
        {
            HealthMax = 20,
            DistAttack = 2,
            DistAlert = 9,
            DistDisengage = 14,
            DistRoam = 3,
            SpeedGround = 7,
            SpeedAir = 8,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnUpdate()
    {
        if (!Mimic.Revealed)
        {
            PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, AmbushRadius);
            if (player != null) Mimic.Reveal(player);
            return;
        }

        base.OnUpdate();
    }
}

[Serializable]
public class LootMimicInfo : EnemyInfo
{
    [NonSerialized] public bool Revealed;

    public override void Initialize()
    {
        base.Initialize();
        Revealed = false;
        HitboxType = HitboxType.Passive;
    }

    public override bool OnHitInternal(Projectile projectile)
    {
        bool hit = base.OnHitInternal(projectile);
        if (hit && Health > 0) Reveal(projectile.SourceInfo as PlayerInfo);
        return hit;
    }

    public void Reveal(PlayerInfo attacker)
    {
        if (Revealed) return;
        Revealed = true;
        HitboxType = HitboxType.Enemy;
        MarkHostile();
        Target = attacker ?? EntityScan.FindNearestPlayer(position, DistAlert);
        PathingStatus = PathingStatus.Pending;
    }
}
