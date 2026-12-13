using UnityEngine;

public class GuardModule : MobModule
{
    private const float DefaultLeashRadius = 20f;

    public Vector3 HomePosition { get; private set; }

    public float LeashRadius { get; private set; }

    public bool IsBeyondLeash => IsOutsideLeash(Machine.transform.position);

    public bool IsOffLeash => IsBeyondLeash || Machine.IsCurrentState<MobReturnHome>();

    public bool IsOutsideLeash(Vector3 position) =>
        (position - HomePosition).sqrMagnitude > LeashRadius * LeashRadius;

    public static GuardModule Attach(Info info, Vector3 home, float leashRadius = DefaultLeashRadius) =>
        info?.Machine != null ? Attach(info.Machine, home, leashRadius) : null;

    public static GuardModule Attach(Machine machine, Vector3 home, float leashRadius = DefaultLeashRadius)
    {
        GuardModule guard = machine.GetModule<GuardModule>();
        if (guard == null) guard = machine.AddModule(new GuardModule());
        if (machine.GetState<MobReturnHome>() == null)
            machine.AddState(new MobReturnHome());
        guard.SetHome(home);
        guard.LeashRadius = leashRadius;
        return guard;
    }

    public void SetHome(Vector3 home) => HomePosition = home;

    public void ReturnHome()
    {
        Info.CancelTarget();
        Machine.SetState<MobReturnHome>();
    }

    public override void Update()
    {
        if (!Helper.IsHost()) return;
        if (IsBeyondLeash && !Machine.IsCurrentState<MobReturnHome>()) ReturnHome();
    }
}
