using UnityEngine;

public class ChargerMachine : HostileMeleeMachine
{
    private const float ChargeMinRange = 4f;
    private const float ChargeMaxRange = 9f;
    private const float ChargeCooldown = 6f;

    private float _cooldown;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobLunge());
        _cooldown = ChargeCooldown * 0.5f;
    }

    public override void OnUpdate()
    {
        _cooldown -= Time.deltaTime;

        if (_cooldown <= 0f && IsCurrentState<DefaultState>() && Info.Target != null &&
            !Info.Target.Destroyed && Helper.IsHost())
        {
            float distance = Vector3.Distance(Info.Target.position, transform.position);
            if (distance >= ChargeMinRange && distance <= ChargeMaxRange)
            {
                _cooldown = ChargeCooldown;
                SetState<MobLunge>();
                return;
            }
        }

        base.OnUpdate();
    }
}
