using UnityEngine;

public abstract class NPCMachine : GroundMobMachine
{
    private const float FleeSpeed = 6f;
    private const float FleeFallback = 12f;

    protected virtual ID DefensiveWeapon => ID.SteelSword;

    protected virtual bool LeavesAtDusk => false;

    protected virtual bool Wanders => false;

    protected virtual float LeaveDistance => 30f;

    public CaravanMachine Caravan;

    private float _leaveAt;

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle(600));
        AddState(new MobChase());
        AddState(new MobHit());
        AddState(new MobAttackSwing());
        AddState(new MobAttackThrust());
        AddState(new MobAttackThrow());
        AddState(new DialogueState(new Dialogue()));
        AddState(new EquipSelectState());
        AddState(new MobFleeDespawn(LeaveDistance));

        Info.SetEquipment(new ItemSlot(DefensiveWeapon));
    }

    public override void OnUpdate()
    {
        if (IsInteracting || IsCurrentState<MobHit>()) return;

        if (IsCurrentState<MobAttackSwing>()) return;

        if (IsCurrentState<MobFleeDespawn>())
        {
            if (Time.time >= _leaveAt) Depart();
            return;
        }

        if (UpdateThreat()) return;

        if (ShouldLeave())
        {
            WalkAway();
            return;
        }

        if (Caravan != null)
        {
            UpdateCaravanFollow(Caravan);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        if (Wanders) RoamOrIdle();
        else SetState<MobIdle>();
    }

    private const float AlertRadius = 6f;
    private const float AlertInterval = 20f;
    private float _alertAt;

    public override void LateUpdate()
    {
        base.LateUpdate();

        if (!Helper.IsHost() || Info.HasTalked || Time.time < _alertAt) return;
        if (EntityScan.FindNearestPlayer(transform.position, AlertRadius) == null) return;

        _alertAt = Time.time + AlertInterval;
        GetModule<BarkModule>()?.Say("Over here — come see!");
    }

    protected void BeginInteraction()
    {
        if (Info.Target is EnemyInfo) Info.CancelTarget();
        InteractBounce();
    }

    protected virtual bool ShouldLeave() => LeavesAtDusk && Environment.IsDusk;

    protected void WalkAway()
    {
        PlayerInfo player = Main.PlayerInfo;
        if (player == null || player.Destroyed)
        {
            Depart();
            return;
        }

        _leaveAt = Time.time + FleeFallback;
        Info.SpeedGround = FleeSpeed;
        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFleeDespawn>();
    }

    protected virtual void Depart()
    {
        Info.Destroy();
        Unload();
    }

    protected void ShowDialogue(Dialogue dialogue)
    {
        DialogueState state = GetState<DialogueState>();
        state.DialogueData = dialogue;
        SetState<DialogueState>();
        InteractBounce();
    }

    protected void ToggleStation<T>() where T : State
    {
        if (IsCurrentState<T>())
        {
            SetState<DefaultState>();
            InteractBounce();
            return;
        }

        SetState<T>();
        InteractBounce();
    }

    protected bool UpdateThreat()
    {
        if (Info.Target is EnemyInfo enemy &&
            (enemy.Destroyed || enemy.Burrowing ||
             Helper.SquaredDistance(enemy.position, transform.position) >
             Info.DistDisengage * Info.DistDisengage))
            Info.CancelTarget();

        if (Info.Target != null && Info.Target != Caravan?.Info && Info.Target is not EnemyInfo)
            Info.CancelTarget();

        if (Info.Target == null || Info.Target == Caravan?.Info)
        {
            Info.Target = EntityScan.FindNearest(transform.position, Info.DistAlert,
                info => info is EnemyInfo threat && !threat.Destroyed && !threat.Burrowing);
            if (Info.Target != null)
                Info.PathingStatus = PathingStatus.Pending;
        }

        if (Info.Target is not EnemyInfo) return false;

        if (Helper.SquaredDistance(Info.Target.position, transform.position) <
            Info.DistAttack * Info.DistAttack)
        {
            Info.AimPosition = Info.Target.position;
            SetState<MobAttackSwing>();
        }
        else
            SetState<MobChase>();
        return true;
    }
}
