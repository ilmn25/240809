using UnityEngine;

public class ChickMachine : AnimalMachine, IActionSecondaryInteract, INestDweller
{
    private const float NestLeash = 6f;

    protected override string BarkText => "peep peep";

    public void SetNest(Vector3 nest) => GuardModule.Attach(this, nest, NestLeash);

    public void OnActionSecondary(Info info)
    {
        if (Info.Target != null) return;
        FloatingText.Say(Info, BarkText);
    }

    public static Info CreateInfo()
    {
        return new ChickInfo()
        {
            HealthMax = 16,     // fragile baby chick
            SpeedGround = 8,   // quick to scurry
            SpeedAir = 9,
            PathAir = 3,
            DistAlert = 10,    // how far a chick will follow a hen
            DistFollow = 1.5f, // how close chicks huddle to a hen
            DistRoam = 3
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobChaseAction());
    }

    public override void OnUpdate()
    {
        if (!IsCurrentState<DefaultState>()) return;

        // Chicks just trail the nearest hen; otherwise they wander nearby.
        if (FollowHen()) return;

        if (Info.Target != null)
            Info.CancelTarget(); // stale target after being hit — rejoin the hen

        if (Random.value > 0.5f)
            SetState<MobRoam>();
        else
            SetState<MobIdle>();
    }

    // Baby chicks trail the nearest hen when nothing is spooking them.
    private bool FollowHen()
    {
        GuardModule guard = GetModule<GuardModule>();
        if (guard.IsOffLeash) return false;

        Info hen = EntityScan.FindNearest(transform.position, NestLeash, i => i.Machine is HenMachine);
        if (hen == null || guard.IsOutsideLeash(hen.position)) return false;
        if ((hen.position - transform.position).sqrMagnitude < Info.DistFollow * Info.DistFollow) return false;

        Info.Target = hen;
        Info.ActionType = IActionType.Follow;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChaseAction>();
        return true;
    }
}
