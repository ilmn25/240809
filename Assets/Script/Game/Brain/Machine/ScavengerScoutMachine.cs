using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Barks when it spots the party, then runs. Once it is off screen it waits a beat,
/// calls a siege pack around the party and comes back in to fight with them. Killing it before
/// the call goes off stops the summon.</summary>
public class ScavengerScoutMachine : GroundMobMachine
{
    private const float SpotRadius = 6f;
    private const int OffscreenDistance = 20;
    private const float SummonDelay = 5f;
    private const int MinPack = 3;
    private const int MaxPack = 6;
    private const int WavesPerExtra = 4;

    private static readonly ID[] PackMobs =
    {
        ID.Scavenger, ID.Scavenger, ID.Scavenger, ID.Scavenger,
    };

    private const float ThrowRange = 8f;
    private const float ThrowInterval = 1.5f;

    private static readonly ID[] Junk =
    {
        ID.Sticks, ID.Flint, ID.Acorn, ID.Shell,
    };

    private sealed class JunkThrow : MobLob
    {
        public JunkThrow() : base(null, aimAtFeet: true) { }

        protected override ProjectileInfo TakeShot() =>
            new ThrownItemProjectileInfo(new ItemSlot(Junk[Random.Range(0, Junk.Length)]), drop: false);
    }

    private enum Phase { Roaming, Fleeing, Waiting, Fighting }

    private Phase _phase;
    private PlayerInfo _spotted;
    private float _summonAt;
    private float _nextThrow;

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 12,
            DistAttack = 2,
            DistAlert = 11,
            DistDisengage = 30,
            DistEscape = OffscreenDistance,
            DistRoam = 6,
            SpeedGround = 5,
            SpeedAir = 6,
            PathJump = 1,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobRoam());
        AddState(new MobChase());
        AddState(new MobHit());
        AddState(new JunkThrow());
        AddState(new MobEscape { StopDistance = OffscreenDistance });
        _phase = Phase.Roaming;
        _spotted = null;
        _summonAt = 0f;
        _nextThrow = 0f;
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost()) return;

        switch (_phase)
        {
            case Phase.Roaming:
                UpdateRoaming();
                break;
            case Phase.Fleeing:
                UpdateFleeing();
                break;
            case Phase.Waiting:
                UpdateWaiting();
                break;
            case Phase.Fighting:
                UpdateFighting();
                break;
        }
    }

    private void UpdateRoaming()
    {
        if (!IsCurrentState<DefaultState>()) return;

        PlayerInfo spotted = EntityScan.FindNearestPlayer(transform.position, SpotRadius);
        if (spotted == null)
        {
            RoamOrIdle();
            return;
        }

        Spotted(spotted);
    }

    private void UpdateFleeing()
    {
        if (_spotted == null || _spotted.Destroyed)
        {
            _phase = Phase.Roaming;
            Info.CancelTarget();
            return;
        }

        if (Vector3.Distance(transform.position, _spotted.position) >= OffscreenDistance)
        {
            _phase = Phase.Waiting;
            _summonAt = Time.time + SummonDelay;
            return;
        }

        if (IsCurrentState<DefaultState>()) StartFleeing();
    }

    private void UpdateWaiting()
    {
        PlayerInfo spotted = EntityScan.FindNearestPlayer(transform.position, SpotRadius);
        if (spotted != null)
        {
            Spotted(spotted);
            return;
        }

        if (Time.time < _summonAt) return;

        _phase = Phase.Fighting;
        CallPack();
    }

    private void UpdateFighting()
    {
        UpdateAggro();
        if (!IsCurrentState<DefaultState>()) return;
        if (Info.Target == null)
        {
            RoamOrIdle();
            return;
        }

        if (Vector3.Distance(Info.Target.position, transform.position) > ThrowRange)
        {
            Info.PathingStatus = PathingStatus.Pending;
            SetState<MobChase>();
            return;
        }

        if (Time.time < _nextThrow) return;
        _nextThrow = Time.time + ThrowInterval;
        Info.AimPosition = Info.Target.position;
        SetState<JunkThrow>();
    }

    private void Spotted(PlayerInfo player)
    {
        _spotted = player;
        _phase = Phase.Fleeing;
        FloatingText.Say(Info, "Intruders! Call the pack!", BarkModule.SiegeWarnColor);
        StartFleeing();
    }

    private void StartFleeing()
    {
        Info.Target = _spotted;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobEscape>();
    }

    private void CallPack()
    {
        PlayerInfo player = _spotted is { Destroyed: false } target
            ? target
            : EntityScan.FindNearestPlayer(transform.position, Scene.LogicDistance);
        if (player == null)
        {
            _phase = Phase.Roaming;
            return;
        }

        int count = Mathf.Clamp(MinPack + Siege.Wave / WavesPerExtra, MinPack, MaxPack);
        for (int i = 0; i < count; i++)
        {
            ID id = PackMobs[Random.Range(0, PackMobs.Length)];
            SiegeArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }

        if (Info is EnemyInfo enemy) enemy.Hunt(player);
        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;
    }
}