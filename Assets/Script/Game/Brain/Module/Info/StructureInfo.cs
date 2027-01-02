using System;
using UnityEngine;

public enum OperationType { Mining, Dismantling, Cutting, None, Chopping }

[System.Serializable]
public class SpriteStructureInfo : StructureInfo
{
}
[System.Serializable]
public class GatherableInfo : SpriteStructureInfo
{
    public override bool IsGatherable => true;
}
[System.Serializable]
public class StructureInfo : Info
{
    public float Health; 
    public float MaxHealth;
    public int threshold = 1;
    public SfxID SfxHit;
    public SfxID SfxDestroy;
    public ID Loot;
    public OperationType operationType;
    public virtual bool IsDismantlable =>
        Item.GetItem(id) is { Type: ItemType.Structure } && ItemRecipe.GetRecipe(id) != null;
    public virtual bool IsWorkJob => true;
    public virtual bool IsGatherable => false;
    public virtual bool ShowsHealth => true;
    protected virtual bool CanDismantleNow => true;
    protected virtual string DismantleBlockedMessage => "I should empty it first.";
    public bool SpawnsRubble = true;
    public bool GlowOn;
    public bool Spent;
    public int UnitRespawnDay;
    public bool PlayerBuilt;
    public bool Natural => !PlayerBuilt;
    public ID KeyId = ID.Null;
    [NonSerialized] public SpriteRenderer SpriteRenderer; 

    public override void Initialize()
    {
        SpriteRenderer = Machine.transform.Find("Sprite").GetComponent<SpriteRenderer>();
        if (MaxHealth <= 0f) MaxHealth = Mathf.Max(1f, Health);
    }

    public void Repair(float amount, MobInfo source = null)
    {
        if (Destroyed || !IsDismantlable || amount <= 0f || Health >= MaxHealth) return;
        float healed = Mathf.Min(MaxHealth - Health, amount);
        Health += healed;
        FloatingText.ShowHeal(position + Vector3.up * 0.9f, Mathf.Max(1, Mathf.RoundToInt(healed)));
        if (source != null) Audio.PlaySFX(SfxHit, position);
    }

    private static Vector3 DropOffset()
    {
        return new Vector3(
            UnityEngine.Random.value > 0.5f ? 0.65f : -0.65f,
            1.8f,
            UnityEngine.Random.value > 0.5f ? 0.65f : -0.65f);
    }

    public static Vector3 DropPosition(Vector3 origin)
    {
        Vector3 offset = DropOffset();
        Vector3 drop = origin + offset;
        return LandsOnFloor(Vector3Int.FloorToInt(drop), Vector3Int.FloorToInt(origin).y - 1)
            ? drop
            : origin + Vector3.up * offset.y;
    }

    private static bool LandsOnFloor(Vector3Int cell, int minFloorY)
    {
        if (!World.IsInWorldBounds(cell) || !NavMap.IsAir(cell)) return false;
        Vector3Int floor = NavMap.DropToGround(cell) + Vector3Int.down;
        return floor.y >= minFloorY && World.IsInWorldBounds(floor) && NavMap.Get(floor) != NavMap.Air;
    }

    protected Vector3 OutputPosition() => DropPosition(Machine.transform.position);

    private bool CanBreak(MobInfo attacker)
    {
        if (attacker.HitboxType == HitboxType.Enemy) return !Natural;
        if (attacker.IsNPC || attacker.Equipment == null) return false;
        ProjectileInfo tool = attacker.Equipment.Info.ProjectileInfo;
        return tool.OperationType == operationType && tool.Breaking >= threshold;
    }

    public static bool IsDismantling(MobInfo attacker)
    {
        if (attacker == null || attacker.HitboxType == HitboxType.Enemy) return false;
        return attacker.Equipment?.Info?.ProjectileInfo?.OperationType == OperationType.Dismantling;
    }

    private bool CanDismantle(MobInfo attacker) =>
        IsDismantling(attacker) && IsDismantlable && CanDismantleNow;

    private static float _lastDismantleWarnTime = -999f;

    private void WarnCannotDismantle(MobInfo attacker)
    {
        if (attacker != Main.PlayerInfo) return;
        if (Time.time - _lastDismantleWarnTime < 2f) return;
        _lastDismantleWarnTime = Time.time;
        BarkModule.Notify(DismantleBlockedMessage, BarkModule.WarnColor);
    }

    private bool IsTooWeakTool(MobInfo attacker)
    {
        if (attacker.HitboxType == HitboxType.Enemy || attacker.IsNPC) return false;
        ProjectileInfo tool = attacker.Equipment?.Info?.ProjectileInfo;
        return tool != null && tool.OperationType == operationType && tool.Breaking < threshold;
    }

    private void ShowTooWeakHit(MobInfo attacker)
    {
        Audio.PlaySFX(SfxHit, position);
        if (attacker == Main.PlayerInfo)
            FloatingText.ShowNoDamage(position + Vector3.up * 0.9f);
    }

    private static float _lastToolWarnTime = -999f;

    private void WarnToolTooWeak(MobInfo attacker)
    {
        if (attacker != Main.PlayerInfo || attacker.Equipment?.Info?.ProjectileInfo == null) return;
        ProjectileInfo tool = attacker.Equipment.Info.ProjectileInfo;
        if (tool.OperationType != operationType || tool.Breaking >= threshold) return;
        if (Time.time - _lastToolWarnTime < 2f) return;
        _lastToolWarnTime = Time.time;
        BarkModule.Notify("Not with this tool. I need something sharper.", BarkModule.WarnColor);
    }

    private bool IsEnemyContactHit(MobInfo attacker) =>
        !Natural && attacker != null && attacker.HitboxType == HitboxType.Enemy;

    public override bool OnHitInternal(Projectile projectile)
    {
        MobInfo attacker = projectile.SourceInfo;
        if (projectile.Info is ContactDamageProjectileInfo) return IsEnemyContactHit(attacker);
        if (IsDismantling(attacker) && IsDismantlable)
        {
            if (attacker is PlayerInfo && Health < MaxHealth)
                return true;
            if (!CanDismantleNow)
            {
                WarnCannotDismantle(attacker);
                return false;
            }
            if (attacker is PlayerInfo)
                attacker.AcquireTarget(this);
            return true;
        }
        if (!CanBreak(attacker))
        {
            if (IsTooWeakTool(attacker))
                ShowTooWeakHit(attacker);
            WarnToolTooWeak(attacker);
            return false;
        }
        if (attacker is PlayerInfo)
            attacker.AcquireTarget(this);
        return true;
    }

    public override void AbstractHit(Projectile projectile)
    {
        MobInfo attacker = projectile.SourceInfo;
        if (IsDismantling(attacker) && IsDismantlable && attacker is PlayerInfo && Health < MaxHealth)
        {
            Repair(Mathf.Max(1, attacker.Equipment?.Info?.ProjectileInfo?.Breaking ?? 1), attacker);
            return;
        }
        if (CanDismantle(attacker))
        {
            Dismantle(attacker);
            return;
        }
        if (!CanBreak(attacker)) return;
        int damage;
        bool crit;
        if (attacker.HitboxType == HitboxType.Enemy)
            damage = projectile.GetDamage(out crit);
        else
            damage = projectile.GetBreaking(out crit);
        Damage(damage, attacker, crit);
    }

    private void Dismantle(MobInfo attacker)
    {
        if (Destroyed) return;
        Audio.PlaySFX(SfxDestroy, position);
        OnDestroy(attacker);
        Entity.SpawnItem(id, position);
        RemoveFromChunk();
        if (attacker != null && attacker.Target == this)
            attacker.CancelTarget();
        Destroy();
    }

    private void Damage(int damage, MobInfo info, bool crit = false)
    {
        if (Destroyed) return;
        Health -= damage;
        EntitySync.BroadcastStructureHealth(this);
        if (damage > 0)
        {
            FloatingText.ShowDamage(position + Vector3.up * 0.9f, damage, crit, false, uid);
            if (crit)
                Particle.Create(position + Vector3.up * 0.6f, Particles.Spark, true);
            if (info == Main.PlayerInfo)
            {
                if (crit)
                {
                    ScreenShake.Crit();
                    HitStop.Crit();
                }
                else ScreenShake.Hit();
            }
        }
        if (Health <= 0)
        {
            if (AbsorbLethalDamage(info))
            {
                Health = 0f;
                EntitySync.BroadcastStructureHealth(this);
                return;
            }
            if (info == Main.PlayerInfo)
            {
                ScreenShake.Kill();
                HitStop.Kill();
            }
            Audio.PlaySFX(SfxDestroy, position);
            if (Loot != ID.Null)
                SpawnLoot(position);
            if (SpawnsRubble)
                Entity.Spawn(ID.Rubble, Vector3Int.FloorToInt(position));
            OnDestroy(info);
            SpriteDebris.Spawn(SpriteRenderer);
            if (info != null && info.Target == this)
                info.CancelTarget();
            Destroy();
        }
        else
        {
            Audio.PlaySFX(SfxHit, position);
            Particle.Create(position, Particles.HitDust, false);
            if (Machine is StructureMachine structure) structure.ShakeOnHit();

            if (Loot != ID.Null && Health < 25 && UnityEngine.Random.Range(0, 14) == 0)
            {
                if (global::Loot.TryGet(Loot, out global::Loot table))
                    table.SpawnOneRandom(DropPosition(position));
            }
            
            OnHit(info); 
        } 
    }

    private void SpawnLoot(Vector3 dropPosition)
    {
        if (global::Loot.TryGet(Loot, out global::Loot table))
            table.Spawn(dropPosition);
        else
            Entity.SpawnItem(Loot, dropPosition);
    }

    public virtual void OnHit(MobInfo info) { }
    public virtual void OnDestroy(MobInfo info) { }
    public virtual bool AbsorbLethalDamage(MobInfo info) => false;

    public void ApplyEnvironmentalDamage(int damage, bool crit = false, MobInfo attacker = null, bool ignoreNatural = false)
    {
        if (!ignoreNatural && attacker?.HitboxType == HitboxType.Enemy && Natural && Machine is not DoorMachine) return;
        Damage(damage, null, crit);
    }

    protected void RemoveFromChunk()
    {
        World.Inst[World.GetChunkCoordinate(Machine.transform.position)].StaticEntity.Remove(this);
    }

    protected virtual string Status => null;
    public virtual string WorldStatus => Status;
    public virtual Color WorldStatusColor => new Color(1f, 0.9f, 0.55f);

    public override string HoverDetails
    {
        get
        {
            if (WorldStatus is { } status) return status;
            if (id == ID.ConstructionStation)
                return GlowOn ? "Active zone — RMB to open palette" : "RMB to open construction palette";
            if (ShowsHealth && MaxHealth > 0f && Health < MaxHealth)
                return $"HP {Mathf.CeilToInt(Health)}/{Mathf.CeilToInt(MaxHealth)}";
            return null;
        }
    }

    public override string ToString()
    {
        string action = operationType switch
        {
            OperationType.Mining => "Mining",
            OperationType.Dismantling => "Dismantling",
            OperationType.Cutting => "Cutting",
            OperationType.Chopping => "Chopping",
            _ => "Destroying",
        };
        string text = $"{action}: {Helper.ToDisplayName(id)} | HP {Health}";
        string status = Status;
        return status != null ? text + " | " + status : text;
    }
}
