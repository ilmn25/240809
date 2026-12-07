using System.Collections.Generic;

public class VisitorMachine : GroundMobMachine
{
    private static readonly ProjectileInfo ClawProjectile = new ContactDamageProjectileInfo {
        Damage = 8,          // very strong — kills most players in a couple hits
        Knockback = 16,
        CritChance = 20,
        Radius = 1.0f,
    };

    private const int LeaveDelay = 60 * 10;    // frames before it leaves if left alone (~10s)
    private const int FleeDelay = 60 * 3;      // frames it flees after killing (~3s)

    private int _leaveTimer;
    private int _fleeTimer;
    private bool _enraged;

    private VisitorInfo Visitor => (VisitorInfo)Info;

    public static Info CreateInfo()
    {
        PlayerInfo mimic = MimicTarget();
        return new VisitorInfo()
        {
            Mimic = mimic,
            HealthMax = mimic?.HealthMax ?? 8,
            CharSprite = mimic?.CharSprite ?? ID.Chito,
            SpeedGround = 8,
            SpeedAir = 10,
            DistAttack = 2,
            DistFollow = 4,
            DistAlert = 12,
            DistDisengage = 40,
            DistRoam = 6,
        };
    }

    private static PlayerInfo MimicTarget()
    {
        List<PlayerInfo> players = Save.Inst?.players;
        return players is { Count: > 0 } ? players[0] : null;
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobChaseAction());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackSwing(ClawProjectile));
        AddState(new MobAttackThrust());
        AddState(new MobAttackShoot());
        AddState(new MobAttackThrow());
        AddState(new MobEscape());
        AddState(new EquipSelectState());

        PlayerInfo mimic = Visitor.Mimic;
        ItemSlot tool = (mimic?.Equipment) is { Stack: > 0 } held ? held : mimic?.Storage?.GetSelected();
        if (tool is { Stack: > 0 }) Info.SetEquipment(new ItemSlot(tool.ID));
    }

    public override void OnUpdate()
    {
        if (!IsCurrentState<DefaultState>()) return;

        // Enraged: chase and kill the attacker, then flee and despawn.
        if (_enraged)
        {
            if (EngageTarget()) return;

            // Target killed or fled — run away, then despawn shortly after.
            if (++_fleeTimer >= FleeDelay)
                Leave();
            else
                SetState<MobEscape>();
            return;
        }

        // Passive: follow the nearest player. If left alone long enough, wander off.
        if (EntityScan.FindNearestPlayer(transform.position, Info.DistAlert) is { } player)
        {
            Info.Target = player;
            Info.ActionType = IActionType.Follow;
            SetState<MobChaseAction>();
            _leaveTimer = 0;
        }
        else if (++_leaveTimer >= LeaveDelay)
        {
            // No player around — leave.
            Leave();
        }
    }

    /// <summary>Called when the visitor is hit — it locks onto the attacker and
    /// becomes enraged.</summary>
    public void Enrage(Info attacker)
    {
        if (_enraged) return;
        _enraged = true;
        Info.Target = attacker;
        Info.ActionType = IActionType.Hit;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    /// <summary>Removes the visitor and lets the spawner know it's gone.</summary>
    private void Leave()
    {
        EncounterDirector.MarkLeft(EncounterDirector.Kind.Visitor);
        Info.Destroy();
        Unload();
    }
}
