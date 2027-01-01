 
using UnityEngine;

public class SheepMachine : AnimalMachine
{
    protected override string BarkText => "baaaa";

    public static Info CreateInfo()
    {
        return new SheepInfo()
        {
            HealthMax = 32,
            SpeedGround = 5,
            SpeedAir = 5,
            PathAir = 3,
            DistAttack = 3,    // how close the player must be before the flock flees
            DistAlert = 14,    // how far a sheep will follow its flockmates
            DistFollow = 2.5f, // herd spacing: how tight the flock clusters together
            DistEscape = 40,
            DistRoam = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobChaseAction());
        AddState(new MobEscape { StopDistance = 18f });
    }

    public override void OnUpdate()
    {
        BarkRandomly();

        if (IsCurrentState<MobEscape>()) return;

        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAttack);
        if (player != null)
        {
            FleeFrom(player);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target != null)
            Info.CancelTarget();

        if (HerdUp()) return;
        RoamOrIdle();
    }

    public void FleeFrom(Info threat)
    {
        Info.Target = threat;
        if (!IsCurrentState<MobEscape>())
            SetState<MobEscape>();
        else
            GetModule<PathingModule>().SetTarget(PathingTarget.Escape);

        EntityScan.ForEach(transform.position, Info.DistAlert,
            i => i.Machine is SheepMachine other && other != this && !other.IsCurrentState<MobEscape>(),
            i => ((SheepMachine)i.Machine).FleeFrom(threat));
    }

    // Keeps the flock together: follows the nearest sheep that has strayed past herd spacing.
    private bool HerdUp()
    {
        Info flockmate = EntityScan.FindNearest(transform.position, Info.DistAlert, i => i.Machine is SheepMachine s && s != this);
        if (flockmate == null) return false;
        if ((flockmate.position - transform.position).sqrMagnitude < Info.DistFollow * Info.DistFollow) return false; // already huddled

        Info.Target = flockmate;
        Info.ActionType = IActionType.Follow;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChaseAction>();
        return true;
    }
} 