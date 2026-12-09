using UnityEngine;

public abstract class NPCMachine : GroundMobMachine
{
    protected virtual ID DefensiveWeapon => ID.SteelSword;

    protected virtual bool LeavesAtDusk => false;

    public CaravanMachine Caravan;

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

        Info.SetEquipment(new ItemSlot(DefensiveWeapon));
    }

    public override void OnUpdate()
    {
        if (IsInteracting || IsCurrentState<MobHit>()) return;

        if (IsCurrentState<MobAttackSwing>()) return;

        if (UpdateThreat()) return;

        if (LeavesAtDusk && Environment.IsDusk)
        {
            Depart();
            return;
        }

        if (Caravan != null)
        {
            UpdateCaravanFollow(Caravan);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        SetState<MobIdle>();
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
        GetModule<BarkModule>()?.Say("Over here!");
    }

    protected void BeginInteraction()
    {
        if (Info.Target is EnemyInfo) Info.CancelTarget();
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
    }

    protected void ShowGreeting(string text, Sprite portrait = null)
    {
        Dialogue.ShowEvent(text, portrait);
    }

    protected void ToggleStation<T>(string greeting, Sprite portrait = null) where T : State
    {
        if (IsCurrentState<T>())
        {
            SetState<DefaultState>();
            return;
        }

        ShowGreeting(greeting, portrait);
        SetState<T>();
    }

    protected bool UpdateThreat()
    {
        if (Info.Target is EnemyInfo enemy &&
            (enemy.Destroyed ||
             Helper.SquaredDistance(enemy.position, transform.position) >
             Info.DistDisengage * Info.DistDisengage))
            Info.CancelTarget();

        if (Info.Target != null && Info.Target != Caravan?.Info && Info.Target is not EnemyInfo)
            Info.CancelTarget();

        if (Info.Target == null || Info.Target == Caravan?.Info)
        {
            Info.Target = EntityScan.FindNearest(transform.position, Info.DistAlert,
                info => info is EnemyInfo threat && !threat.Destroyed);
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
