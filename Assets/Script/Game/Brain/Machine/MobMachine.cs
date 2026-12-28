using System;
using UnityEngine;

using Random = UnityEngine.Random;

public class MobMachine : EntityMachine, IActionPrimaryAttack
{
    public new MobInfo Info => GetModule<MobInfo>();
    public override void OnSetup()
    {
        if (Info.CharSprite == ID.Null) Info.CharSprite = Info.id;
        transform.Find("Sprite").Find("Char").GetComponent<SpriteRenderer>().sprite =
            Cache.LoadSprite("Sprite/" + Info.CharSprite);
    }
    
    public override void Attack()
    {  
        switch (Info.Equipment.Info.Gesture)
        {
            case ItemGesture.Swing:
            case ItemGesture.Thrust:
                StartMeleeAttack();
                break;
            case ItemGesture.Shoot:
                if (ThrowsItself) SetState<MobAttackThrow>();
                else SetState<MobAttackShoot>();
                break;
        }
    }

    private bool ThrowsItself => Info.Equipment.Info.ProjectileInfo?.Ammo == Info.Equipment.ID;

    protected void StartMeleeAttack()
    {
        if (Info.Equipment?.Info.Gesture == ItemGesture.Thrust) SetState<MobAttackThrust>();
        else SetState<MobAttackSwing>();
    }

    /// <summary>Lock onto the nearest player or friendly NPC on sight; release it
    /// once it retreats well out of disengage range. Aggressive mobs call this from
    /// their OnUpdate; leashed mobs (GuardModule) skip re-acquiring while off
    /// leash or already heading home.</summary>
    protected virtual void UpdateAggro()
    {
        GuardModule guard = GetModule<GuardModule>();
        if (guard != null && guard.IsOffLeash) return;

        AcquireOrRelease(FindNearestAggroTarget);
    }

    /// <summary>Nearest player, friendly NPC or diving bell within alert range.</summary>
    private Info FindNearestAggroTarget()
    {
        Info best = EntityScan.FindNearestPlayer(transform.position, AggroRange);
        Info npc = EntityScan.FindNearest(transform.position, AggroRange, i => i is DynamicInfo d && d.IsNPC);
        if (npc != null && (best == null ||
            (npc.position - transform.position).sqrMagnitude < (best.position - transform.position).sqrMagnitude))
            best = npc;
        Info bell = EntityScan.FindNearest(transform.position, AggroRange, i => i is DivingBellInfo);
        if (bell != null && (best == null ||
            (bell.position - transform.position).sqrMagnitude < (best.position - transform.position).sqrMagnitude))
            best = bell;
        return best;
    }

    private const float RelentlessAggroRange = 96f;

    /// <summary>Alert range, widened for relentless enemies so they re-acquire a party
    /// member no matter how far the wave has drifted from where they spawned.</summary>
    private float AggroRange => Info is EnemyInfo { Relentless: true } ? RelentlessAggroRange : Info.DistAlert;

    /// <summary>Lock onto the player on sight and drop them once they retreat past
    /// disengage range. For mobs that ignore NPCs; <see cref="UpdateAggro"/> also picks
    /// up friendly NPCs.</summary>
    protected void UpdatePlayerAggro() =>
        AcquireOrRelease(() => EntityScan.FindNearestPlayer(transform.position, AggroRange));

    /// <summary>Lock onto the nearest entity matching <paramref name="isThreat"/> within
    /// alert range; release it once it retreats past disengage range.</summary>
    protected void UpdateThreat(Func<Info, bool> isThreat) =>
        AcquireOrRelease(() => EntityScan.FindNearest(transform.position, AggroRange, isThreat));

    private const float AggroScanInterval = 0.25f;
    private float _aggroCooldown;

    private void AcquireOrRelease(Func<Info> find)
    {
        _aggroCooldown -= Time.deltaTime;
        if (_aggroCooldown > 0f) return;
        _aggroCooldown = AggroScanInterval * (1f + Random.value);

        Info nearest = find();
        if (nearest != null)
        {
            if (Info.Target != nearest)
            {
                Info.Target = nearest;
                Info.PathingStatus = PathingStatus.Pending;
            }
        }
        else if (Info.Target != null &&
                 Info is not EnemyInfo { Relentless: true } &&
                 Vector3.Distance(Info.Target.position, transform.position) > Info.DistDisengage)
            Info.CancelTarget();
    }

    /// <summary>Registers the standard mob state set: idle, chase, optional evade/roam,
    /// hit reaction, one attack state and the equip selector.</summary>
    protected void AddMobStates(State attack = null, bool equip = true, bool evade = false, bool roam = true)
    {
        AddState(new MobIdle());
        AddState(new MobChase());
        if (evade) AddState(new MobEvade());
        if (roam) AddState(new MobRoam());
        AddState(new MobHit());
        if (attack != null) AddState(attack);
        AddState(new MobAttackThrust());
        AddState(new MobAttackThrow());
        if (equip) AddState(new EquipSelectState());
    }

    /// <summary>Next step of a melee engagement: swing when the target is in reach, roam
    /// when pathing is stuck, otherwise chase. False when there is no target.</summary>
    protected bool EngageTarget()
    {
        if (Info.Target == null) return false;

        if (Vector3.Distance(Info.Target.position, transform.position) < Info.DistAttack)
        {
            Info.AimPosition = Info.Target.position;
            StartMeleeAttack();
        }
        else if (Info.PathingStatus == PathingStatus.Stuck)
            SetState<MobRoam>();
        else
            SetState<MobChase>();
        return true;
    }

    /// <summary>Wander when there is nothing to fight.</summary>
    protected void RoamOrIdle()
    {
        if (Random.value > 0.5f) SetState<MobRoam>();
        else SetState<MobIdle>();
    }

    protected void SnapToSurface()
    {
        Vector3Int cell = Vector3Int.FloorToInt(transform.position);
        if (!NavMap.TryFindSurface(ref cell)) return;
        Vector3 ground = new Vector3(cell.x + 0.5f, cell.y, cell.z + 0.5f);
        transform.position = ground;
        Info.position = ground;
    }
     
}