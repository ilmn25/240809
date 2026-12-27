using UnityEngine;

/// <summary>A placid cow that travels with the visiting bandwagon. Spawned by
/// CaravanMachine beside the nomads, it trails the wagon and leaves with it —
/// the animal counterpart of the caravan escort.</summary>
public class CowMachine : AnimalMachine
{
    /// <summary>The wagon this cow belongs to, set by CaravanMachine when it
    /// spawns its camp. While set, the cow trails the wagon and leaves when the
    /// wagon flees or despawns.</summary>
    public CaravanMachine Caravan;

    private const float PounceInterval = 3f;
    private float _nextPounceTime;

    protected override string BarkText => "moo";

    public static Info CreateInfo()
    {
        return new CowInfo()
        {
            HealthMax = 40,
            SpeedGround = 5,
            SpeedAir = 5,
            PathAir = 3,
            DistAttack = 2, // how close the cow trails the wagon before settling
            DistAlert = 14,
            DistRoam = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobChase());
        AddState(new MobAttackPounce(1));
    }

    public override void OnUpdate()
    {
        BarkRandomly();

        if (IsCurrentState<MobHit>()) return;

        if (((CowInfo)Info).Retaliating)
        {
            if (!IsCurrentState<DefaultState>()) return;
            UpdateRetaliation();
            return;
        }

        if (Caravan != null)
        {
            UpdateCaravanFollow(Caravan);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        RoamOrIdle();
    }

    public void RallyHerd(PlayerInfo attacker)
    {
        EntityScan.ForEach(transform.position, Info.DistAlert,
            i => i is CowInfo { Retaliating: false } && i != Info,
            i =>
            {
                ((CowInfo)i).Retaliating = true;
                ((CowMachine)i.Machine).Chase(attacker);
            });
    }

    private void UpdateRetaliation()
    {
        CowInfo info = (CowInfo)Info;

        if (info.Target == null)
        {
            info.Retaliating = false;
            return;
        }

        if (Vector3.Distance(info.Target.position, transform.position) > Info.DistDisengage)
        {
            info.Retaliating = false;
            Info.CancelTarget();
            return;
        }

        bool inAttackRange = Vector3.Distance(info.Target.position, transform.position) < Info.DistAttack;
        if (!inAttackRange || Time.time >= _nextPounceTime)
        {
            if (inAttackRange) _nextPounceTime = Time.time + PounceInterval;
            AttackOrChase();
        }
    }
}
