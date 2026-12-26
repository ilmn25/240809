using UnityEngine;

public abstract class NestDwellerMachine : AnimalMachine, IActionSecondaryInteract, INestDweller
{
    private GuardModule _guard;

    protected Vector3 NestPosition { get; private set; }
    protected virtual float NestLeash => 8f;
    protected virtual int PounceCount => 1;

    public override void OnStart()
    {
        base.OnStart();
        NestPosition = transform.position;
        AddState(new MobChase());
        AddState(new MobAttackPounce(PounceCount));
        _guard = GuardModule.Attach(this, NestPosition, NestLeash);
    }

    public void SetNest(Vector3 nest)
    {
        NestPosition = nest;
        if (_guard != null)
            _guard.SetHome(nest);
    }

    public void OnActionSecondary(Info info)
    {
        if (Info.Target != null) return;
        FloatingText.Say(Info, BarkText);
    }

    protected bool ReturnToNest()
    {
        if (!_guard.IsBeyondLeash) return false;
        _guard.ReturnHome();
        return true;
    }
}
