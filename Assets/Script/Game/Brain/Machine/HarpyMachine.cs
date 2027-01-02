 
using UnityEngine;

public class HarpyMachine : GroundMobMachine, ILatcher
{
    protected override bool UsesDoorBash => true;

    private const int StalkDistance = 6;   // how close a lone harpy creeps before stopping
    private const int GroupAttackCount = 3; // harpies needed before they dive in
    private const float GroupRadius = 8f;   // how close harpies must be to count as grouped
    private const float GrabCooldownTime = 2.5f;

    private bool _committed;               // latched once grouped — keeps them attacking
    private float _grabCooldown;

    public bool IsLatched => IsCurrentState<MobHarpyCarry>();
    public bool RestrainsVictim => true;

    public bool Latch(PlayerInfo target)
    {
        if (!Helper.IsHost() || IsLatched || target == null) return false;
        if (!target.AttachLatcher(Info)) return false;
        Info.Target = target;
        SetState<MobHarpyCarry>();
        return true;
    }

    public void Release()
    {
        if (!IsLatched) return;
        EndGrab();
    }

    internal void EndGrab()
    {
        _grabCooldown = GrabCooldownTime;
        SetState<DefaultState>();
    }

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 32,
            DistAttack = 2,
            DistAlert = 16,
            DistDisengage = 26,
            DistRoam = 7,
            PathJump = 10,
            PathAir = -1,
            SpeedGround = 6,
            SpeedAir = 7,
            JumpVelocity = 7,
            CanFly = true,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        _committed = false;
        _grabCooldown = 0f;
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobStalk(StalkDistance));
        AddState(new MobRoam());
        AddState(new MobEvade());
        AddState(new MobHit());
        AddState(new MobHarpyGrab());
        AddState(new MobHarpyCarry());
        AddState(new EquipSelectState());
    }

    public override void OnUpdate()
    {
        if (_grabCooldown > 0f) _grabCooldown -= Time.deltaTime;
        if (!IsCurrentState<DefaultState>()) return;

        // Aggressive: lock onto the player on sight, drop them once they flee.
        UpdatePlayerAggro();

        if (Info.Target == null)
        {
            _committed = false;
            RoamOrIdle();
            return;
        }

        float dist = Vector3.Distance(Info.Target.position, transform.position);

        // Latch onto the attack once enough harpies group up, so a few of them
        // spreading out mid-dive doesn't make the group re-stalk. Siege harpies
        // hunt alone, so they commit immediately.
        if (!_committed && (Info is EnemyInfo { Relentless: true } || GroupedHarpies() >= GroupAttackCount))
            _committed = true;

        // Not committed yet — stalk from a distance.
        if (!_committed)
        {
            if (dist < StalkDistance)
                SetState<MobEvade>(); // too close while stalking: back off
            else if (Info.PathingStatus == PathingStatus.Stuck)
                SetState<MobRoam>();
            else
                SetState<MobStalk>();
            return;
        }

        // Committed — dive in and grab.
        EngageGrab(dist);
    }

    private void EngageGrab(float dist)
    {
        if (dist < Info.DistAttack && _grabCooldown <= 0f)
        {
            Info.AimPosition = Info.Target.position;
            SetState<MobHarpyGrab>();
        }
        else if (Info.PathingStatus == PathingStatus.Stuck)
            SetState<MobRoam>();
        else
            SetState<MobChase>();
    }

    /// <summary>Counts how many harpies are grouped near this one (including itself).</summary>
    private int GroupedHarpies()
    {
        return 1 + EntityScan.Count(transform.position, GroupRadius, i => i.Machine is HarpyMachine h && h != this);
    }

} 