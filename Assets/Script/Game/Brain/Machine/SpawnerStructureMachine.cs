using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base for structures that keep a fixed number of transient units (NPCs or mobs)
/// around them — the Guide by the owl statue, raiders round a dirty tent, a hive's
/// hornets, etc. Units aren't saved, so the structure restores them when it loads
/// and again at the start of each new day.
///
/// There's no per-frame respawn timer to tune: the population is only topped up on
/// (re)load and once per day, so a unit that dies mid-day comes back the next day
/// (or the next time the structure is loaded). A spawner whose unit leaves for good
/// (the Guide hired onto the party) is consumed and never refills.
/// </summary>
public abstract class SpawnerStructureMachine : StructureMachine
{
    /// <summary>How many units this structure keeps around it. Single-"home"
    /// structures (owl statue, tents) keep 1; swarms override this higher.</summary>
    protected virtual int MaxUnits => 1;

    /// <summary>Days a dead unit stays gone before the spawner may bring it back.</summary>
    protected virtual int RespawnDelayDays => 1;

    protected virtual int MaxExtraUnits => 0;

    /// <summary>Hostile spawners (raider tents, hives, spider nests) stay empty in
    /// peaceful worlds; friendly ones (guide, mercenaries) still show up.</summary>
    protected virtual bool SpawnsHostiles => false;

    /// <summary>The info shared by every spawner structure: chopped with an axe and
    /// never leaving rubble. Subclasses wrap this in their own CreateInfo.</summary>
    protected static StructureInfo CreateSpawnerInfo(int health, ID loot) => new()
    {
        Health = health,
        Loot = loot,
        SfxHit = SfxID.HitStone,
        SfxDestroy = SfxID.HitStone,
        operationType = OperationType.Chopping,
        threshold = 1,
        SpawnsRubble = false,
    };

    private readonly List<Info> _units = new List<Info>();
    private int _seenDay = int.MinValue;

    protected bool Spent => Info is StructureInfo { Spent: true };

    /// <summary>True while a unit tracked here is still alive in the world.</summary>
    protected bool IsAlive(Info unit)
        => unit != null && !unit.Destroyed && unit.Machine != null;

    public override void OnStart()
    {
        base.OnStart();
        if (Save.Inst == null) return; // not in a world yet — OnUpdate restores once it exists
        _seenDay = Save.Inst.day;
        RestorePopulation(); // the structure just (re)loaded — bring its units back
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        // No timers — just refill once at the start of each new day.
        if (Save.Inst == null) return;
        TrackUnitDeaths();
        if (Save.Inst.day == _seenDay) return;
        _seenDay = Save.Inst.day;
        RestorePopulation();
    }

    private void TrackUnitDeaths()
    {
        if (RespawnDelayDays <= 1 || Spent || Info is not StructureInfo structure) return;
        for (int i = _units.Count - 1; i >= 0; i--)
        {
            if (IsAlive(_units[i])) continue;
            _units.RemoveAt(i);
            if (structure.UnitRespawnDay <= Save.Inst.day)
                structure.UnitRespawnDay = Save.Inst.day + RespawnDelayDays;
        }
    }

    /// <summary>Spawns one unit. <paramref name="index"/> runs from the current
    /// head count up to <see cref="MaxUnits"/>, so multi-unit spawners can spread
    /// spawns out across the available slots. Return the spawned Info, or null if
    /// nothing was (or could be) spawned.</summary>
    protected abstract Info SpawnUnit(int index);

    protected Info SpawnExtraUnit()
    {
        if (!Helper.IsHost()) return null;
        _units.RemoveAll(u => !IsAlive(u));
        if (Spent || _units.Count >= MaxUnits + MaxExtraUnits) return null;
        if (Info is StructureInfo structure && Save.Inst != null && Save.Inst.day < structure.UnitRespawnDay) return null;
        if (SpawnsHostiles && Save.Inst?.Difficulty == MobDifficulty.Peaceful) return null;
        Info unit = SpawnUnit(_units.Count);
        if (unit != null) _units.Add(unit);
        return unit;
    }

    /// <summary>Drops dead units and spawns just enough to reach MaxUnits. Safe to
    /// call at any time — it only ever tops up the shortfall.</summary>
    private void RestorePopulation()
    {
        if (!Helper.IsHost()) return;
        _units.RemoveAll(u => !IsAlive(u));
        if (Spent) return;
        if (Info is StructureInfo structure && Save.Inst.day < structure.UnitRespawnDay) return;
        if (!SpawnsHostiles && Environment.IsNightTime) return;
        if (SpawnsHostiles && Save.Inst?.Difficulty == MobDifficulty.Peaceful) return;
        for (int i = _units.Count; i < MaxUnits; i++)
        {
            Info unit = SpawnUnit(i);
            if (unit != null)
                _units.Add(unit);
        }
    }
}
