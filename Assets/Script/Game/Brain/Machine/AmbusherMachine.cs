using UnityEngine;

/// <summary>Lies in wait, dead still, until something walks into reach — then springs
/// with a lunge and fights like any melee mob from there on.</summary>
public class AmbusherMachine : HostileMeleeMachine
{
    private const float AmbushRange = 7f;

    private bool _sprung;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobLunge());
        _sprung = false;
    }

    public override void OnUpdate()
    {
        if (Info is EnemyInfo { Relentless: true } || _sprung || Info.Target != null)
        {
            base.OnUpdate();
            return;
        }

        if (!Helper.IsHost()) return;

        PlayerInfo prey = EntityScan.FindNearestPlayer(transform.position, AmbushRange);
        if (prey == null) return;

        _sprung = true;
        Info.Target = prey;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobLunge>();
    }
}
