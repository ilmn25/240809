using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Robs the party's AI members: walks up to the nearest ally, lifts a whole stack
/// out of their bag, shows it off and bolts. Killing it drops the loot.</summary>
public class PocketThiefMachine : GroundMobMachine
{
    private const int FleeDistance = 24;
    private const float StealReach = 1.6f;

    public static Info CreateInfo()
    {
        return new PocketThiefInfo()
        {
            HealthMax = 14,
            DistAttack = 2,
            DistAlert = 10,
            DistDisengage = 20,
            DistEscape = FleeDistance,
            DistRoam = 6,
            SpeedGround = 9,
            SpeedAir = 10,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobFleeDespawn(FleeDistance));
        AddState(new EquipSelectState());
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost() || !IsCurrentState<DefaultState>()) return;

        PlayerInfo target = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert,
            player => player != Main.PlayerInfo && !player.IsDelver && !player.IsRestrained);
        if (target == null)
        {
            RoamOrIdle();
            return;
        }

        if (Vector3.Distance(target.position, transform.position) <= StealReach)
        {
            StealFrom(target);
            return;
        }

        Info.Target = target;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    private void StealFrom(PlayerInfo victim)
    {
        ItemSlot stolen = TakeStack(victim);
        if (stolen == null)
        {
            RoamOrIdle();
            return;
        }

        Info.SetEquipment(stolen);
        Info.Target = victim;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFleeDespawn>();
    }

    private static ItemSlot TakeStack(PlayerInfo victim)
    {
        if (victim.Storage?.List == null) return null;

        int start = Random.Range(0, victim.Storage.List.Count);
        for (int i = 0; i < victim.Storage.List.Count; i++)
        {
            ItemSlot slot = victim.Storage.List[(start + i) % victim.Storage.List.Count];
            if (slot is not { Stack: > 0 }) continue;
            ItemSlot stolen = slot.Clone();
            slot.clear();
            victim.Storage.NotifyChanged();
            Inventory.RefreshInventory();
            return stolen;
        }
        return null;
    }
}

[Serializable]
public class PocketThiefInfo : EnemyInfo
{
    protected override void OnUpdate()
    {
        if (Health <= 0) DropHeld();
        base.OnUpdate();
    }

    private void DropHeld()
    {
        if (Equipment is not { Stack: > 0 } held) return;
        SetEquipment(null);
        Entity.SpawnItem(held, Machine.transform.position, stackOnSpawn: false);
    }
}
