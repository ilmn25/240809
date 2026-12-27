using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>A tree that's secretly alive. By day it roots itself and passes for a tree;
/// at night it creeps toward the player and follows from a distance. If the player
/// attacks it, it drops a little loot and flees, despawning once it gets away.
/// Killing it outright drops more loot.</summary>
public class TreeMimicMachine : GroundMobMachine
{
    private const int FollowDistance = 6;   // how close it creeps before stopping
    private const int FleeDistance = 30;     // how far it flees before despawning

    private static readonly ID[] FleeAmmo = { ID.Sticks, ID.Wood, ID.Acorn, ID.MourningWood };

    private sealed class FleeThrow : MobFleeDespawn
    {
        private const float ThrowInterval = 1.1f;
        private const float ThrowRange = 18f;
        private const float TelegraphSpeed = 0.3f;
        private const float WindupTime = 0.34f;
        private const float SwingTime = 0.17f;
        private const float CooldownTime = 0.5f;
        private float _nextThrow;
        private float _stepAt;
        private int _step;

        public FleeThrow(float fleeDistance) : base(fleeDistance) { }

        public override void OnEnterState()
        {
            base.OnEnterState();
            _nextThrow = Time.time + 0.5f;
        }

        public override void OnExitState()
        {
            base.OnExitState();
            _step = 0;
            _stepAt = 0f;
            Info.Animator.speed = 1f;
            Info.Animator.Play("EquipIdle", 0, 0f);
        }

        public override void OnUpdateState()
        {
            base.OnUpdateState();
            if (!Helper.IsHost() || Info.Destroyed || Info.Target == null) return;

            switch (_step)
            {
                case 1:
                    if (Time.time >= _stepAt) Release();
                    return;
                case 2:
                    if (Time.time >= _stepAt) StartCooldown();
                    return;
                case 3:
                    if (Time.time >= _stepAt) EndThrow();
                    return;
            }

            if (Time.time < _nextThrow) return;
            if (Vector3.Distance(Machine.transform.position, Info.Target.position) > ThrowRange) return;
            _step = 1;
            _stepAt = Time.time + WindupTime;
            Info.Animator.speed = TelegraphSpeed;
            Info.Animator.Play("EquipSwingTelegraph", 0, 0f);
        }

        private void Release()
        {
            _step = 2;
            _stepAt = Time.time + SwingTime;
            Info.Animator.speed = 1f;
            Info.Animator.Play("EquipSwing", 0, 0f);
            if (Info.Target == null || Info.Target.Destroyed) return;
            Projectile.Spawn(Info.SpriteToolTrack.position,
                Info.Target.position + Vector3.up * MobInfo.AimBodyHeight,
                new ThrownItemProjectileInfo(new ItemSlot(FleeAmmo[Random.Range(0, FleeAmmo.Length)]), drop: false),
                Info.targetHitboxType, Info);
        }

        private void StartCooldown()
        {
            _step = 3;
            _stepAt = Time.time + CooldownTime;
            Info.Animator.Play("EquipSwingCooldown", 0, 0.5f);
        }

        private void EndThrow()
        {
            _step = 0;
            _nextThrow = Time.time + ThrowInterval;
            Info.Animator.Play("EquipIdle", 0, 0f);
        }
    }

    public static Info CreateInfo()
    {
        return new TreeMimicInfo()
        {
            HealthMax = 30,
            DistAttack = 2,
            DistAlert = 16,            // how far away it notices and starts following
            DistDisengage = FleeDistance,
            DistEscape = FleeDistance,
            DistRoam = 4,
            SpeedGround = 7,
            SpeedAir = 8,
            PathJump = 1,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobStalk(FollowDistance));
        AddState(new MobRoam());
        AddState(new FleeThrow(FleeDistance));
        AddState(new MobHit());
        AddState(new EquipSelectState());
    }

    public override void OnUpdate()
    {
        if (IsCurrentState<MobFleeDespawn>())
            return;

        if (!Environment.IsNight(Save.Inst.weather))
        {
            Info.KnockBackResistance = 0f;
            if (IsCurrentState<MobIdle>()) return;
            Info.Target = null;
            Info.PathingStatus = PathingStatus.Stuck;
            SetState<MobIdle>();
            return;
        }

        if (!IsCurrentState<DefaultState>())
            return;

        Info.KnockBackResistance = 1f;

        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert);

        if (player != null)
        {
            if (Vector3.Distance(player.position, transform.position) > FollowDistance)
            {
                Info.Target = player;
                Info.PathingStatus = PathingStatus.Pending;
                SetState<MobStalk>();
            }
            else
            {
                Info.Target = null;
                Info.PathingStatus = PathingStatus.Stuck;
                SetState<MobIdle>();
            }
        }
        else if (Random.value > 0.5f)
            SetState<MobRoam>();
        else
            SetState<MobIdle>();
    }

    public void StartFlee()
    {
        Info.KnockBackResistance = 1f;
        Info.Target = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert);
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFleeDespawn>();
    }
}
