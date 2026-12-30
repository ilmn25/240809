using System.Collections.Generic;
using UnityEngine;

/// <summary>Flying hive-guard that stings anything near it with a dodgable swing.</summary>
public class HornetMachine : GroundMobMachine
{
    private const float SwarmRadius = 16f;
    private const float SwarmLeash = 20f;
    private const float HiveAlarmRadius = 20f;

    private static readonly ProjectileInfo StingProjectile = new SwingProjectileInfo {
        Damage = 1,
        Knockback = 5,
        CritChance = 10,
        Radius = 1f,
    };

    private Info _swarmTarget;

    public static Info CreateInfo()
    {
        return new HornetInfo()
        {
            HealthMax = 6,
            DistAttack = 2,
            DistAlert = 7,
            DistDisengage = 7,
            DistRoam = 5,
            PathJump = 10,
            PathAir = -1,
            SpeedGround = 4f,
            SpeedAir = 4f,
            JumpVelocity = 7f,
            CanFly = true,
        };
    }

    public override void OnStart()
    {
        Info.targetHitboxType = HitboxType.Friendly; // sting players, NPCs and animals
        base.OnStart();

        AddMobStates(new MobAttackSwing(StingProjectile), equip: false);
    }

    public override void OnUpdate()
    {
        if (!IsCurrentState<DefaultState>()) return;

        if (_swarmTarget != null)
        {
            if (_swarmTarget.Destroyed || Vector3.Distance(_swarmTarget.position, transform.position) > SwarmLeash)
                _swarmTarget = null;
            else if (Info.Target == _swarmTarget)
            {
                EngageTarget();
                return;
            }
        }

        UpdateThreat(IsThreat);
        if (!EngageTarget()) RoamOrIdle();
    }

    public void Alarm(Info attacker)
    {
        if (!Helper.IsHost() || attacker == null || attacker.Destroyed) return;
        SwarmOn(attacker);
        var hives = new List<HiveMachine>();
        foreach (Info info in global::Info.Dictionary.Values)
        {
            if (info.Destroyed) continue;
            Vector3 offset = info.position - transform.position;
            if (info.Machine is HornetMachine hornet && hornet != this && offset.sqrMagnitude <= SwarmRadius * SwarmRadius)
                hornet.SwarmOn(attacker);
            else if (info.Machine is HiveMachine hive && offset.sqrMagnitude <= HiveAlarmRadius * HiveAlarmRadius)
                hives.Add(hive);
        }
        foreach (HiveMachine hive in hives)
            hive.Alarm(attacker);
    }

    public void SwarmOn(Info attacker)
    {
        if (!Helper.IsHost() || attacker == null || attacker.Destroyed) return;
        _swarmTarget = attacker;
        Info.Target = attacker;
        Info.ActionType = IActionType.Hit;
        Info.PathingStatus = PathingStatus.Pending;
        if (!IsCurrentState<MobHit>())
            SetState<MobChase>();
    }

    private static bool IsThreat(Info i)
    {
        if (i is EnemyInfo) return false; // don't sting fellow hornets/hostiles
        return i is DynamicInfo d && d.Health > 0;
    }
}

[System.Serializable]
public class HornetInfo : EnemyInfo
{
    protected override void OnHit(Projectile projectile)
    {
        base.OnHit(projectile);
        if (projectile.SourceInfo == null) return;
        if (Machine is HornetMachine hornet)
            hornet.Alarm(projectile.SourceInfo);
    }
}
