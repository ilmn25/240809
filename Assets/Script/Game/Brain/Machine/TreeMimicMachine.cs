using System.Collections;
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
        private const float RootThrowHeight = 0.6f;
        private CoroutineTask _task;

        public FleeThrow(float fleeDistance) : base(fleeDistance) { }

        public override void OnEnterState()
        {
            base.OnEnterState();
            _task = new CoroutineTask(ThrowRoutine());
        }

        public override void OnExitState()
        {
            base.OnExitState();
            _task?.Stop();
            _task = null;
            MobAnim.Idle(Info.Animator);
        }

        private IEnumerator ThrowRoutine()
        {
            yield return new WaitForSeconds(0.5f);
            while (Info.Target != null && !Info.Target.Destroyed)
            {
                yield return new WaitForSeconds(ThrowInterval);
                if (Info.Target == null || Info.Target.Destroyed) break;
                if (Vector3.Distance(Machine.transform.position, Info.Target.position) > ThrowRange) continue;
                Info.Animator.speed = TelegraphSpeed;
                yield return MobAnim.Wait(Info.Animator, MobAnim.SwingTelegraphClip);
                Info.Animator.speed = 1f;
                yield return MobAnim.Wait(Info.Animator, MobAnim.SwingClip, Throw);
                yield return MobAnim.Wait(Info.Animator, MobAnim.SwingCooldownClip);
                MobAnim.Idle(Info.Animator);
            }
        }

        private void Throw()
        {
            if (Info.Target == null || Info.Target.Destroyed) return;
            Vector3 origin = Machine.transform.position + Vector3.up * RootThrowHeight;
            Projectile.Spawn(origin,
                Info.Target.position + Vector3.up * MobInfo.AimBodyHeight,
                new ThrownItemProjectileInfo(new ItemSlot(FleeAmmo[Random.Range(0, FleeAmmo.Length)]), drop: false),
                Info.targetHitboxType, Info);
        }
    }

    public static Info CreateInfo()
    {
        return new TreeMimicInfo()
        {
            HealthMax = 60,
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
