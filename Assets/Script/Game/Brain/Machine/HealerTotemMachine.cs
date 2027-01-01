using UnityEngine;

/// <summary>A siege support shrine: it never fights, it just mends nearby enemies. The party's
/// AI will not target a structure, so only the player can chop it down. It crumbles at dawn.</summary>
public class HealerTotemMachine : StructureMachine
{
    private const float HealRadius = 7f;
    private const float HealInterval = 2f;
    private const int HealAmount = 2;

    private float _nextHeal;

    public static Info CreateInfo()
    {
        return new StructureInfo()
        {
            Health = 40,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            operationType = OperationType.Chopping,
            threshold = 1,
            SpawnsRubble = false,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        _nextHeal = 0f;
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;

        if (!Environment.IsNight(Save.Inst.weather))
        {
            Crumble();
            return;
        }

        if (Time.time < _nextHeal) return;
        _nextHeal = Time.time + HealInterval;

        EntityScan.ForEach(transform.position, HealRadius,
            info => info is EnemyInfo { Health: > 0 } enemy && enemy.Health < enemy.HealthMax,
            info => ((EnemyInfo)info).ApplyHeal(HealAmount));
    }

    private void Crumble()
    {
        World.Inst[World.GetChunkCoordinate(transform.position)].StaticEntity.Remove(Info);
        Info.Destroy();
    }
}
