using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>An NPC that shows a one-line notice when its encounter spawns.</summary>
public interface IEncounterAnnounce
{
    string Announce { get; }
}

/// <summary>Scheduled world encounters, each a daily roll: lone survivors and
/// travellers asking for goods during the day (Death Road to Canada style), the
/// mysterious visitor after the night's raid, and the nomad caravan every third
/// day. Every entry owns its trigger rule and arrival message, and at most one of
/// each may be alive at a time. All encounters drop in just off screen via
/// <see cref="SpawnPlacement"/>. Survivors, petitioners and the visitor call back
/// into <see cref="MarkLeft"/> when they leave so the next roll can happen.</summary>
public static class EncounterDirector
{
    public enum Kind { Survivor, Visitor, Caravan, Petitioner }

    private sealed class Encounter
    {
        public readonly Kind Type;
        private readonly Func<int, bool> _isDue; // (day)
        private readonly Func<ID> _roll;              // which entity to spawn
        private readonly string _message;             // shown on arrival; null = none

        private Info _active;

        public Encounter(Kind kind, Func<int, bool> isDue,
                         Func<ID> roll, string message = null)
        {
            Type = kind;
            _isDue = isDue;
            _roll = roll;
            _message = message;
        }

        /// <summary>A survivor whose world was unloaded (or who died) no longer blocks the roll.</summary>
        public bool IsActive => _active != null && !_active.Destroyed && _active.Machine != null;

        public bool IsDue(int day) => _isDue(day);

        public void Spawn()
        {
            _active = Entity.Spawn(_roll(), SpawnPlacement.OffScreenFromPlayer());

            if (_active?.Machine is IEncounterAnnounce announcer)
                BarkModule.Notify(announcer.Announce, BarkModule.NpcWarnColor);
            else if (_message != null)
                BarkModule.Notify(_message, BarkModule.NpcWarnColor);
        }

        public void MarkLeft() => _active = null;
    }

    private static readonly ID[] Survivors =
    {
        ID.WoundedDelver, ID.Deserter, ID.Pilgrim, ID.RenegadeCultist, ID.StarvingStranger,
        ID.BoundNPC,
    };

    private static readonly Encounter Visitor = new(
        Kind.Visitor,
        isDue: _ => true,
        roll: () => ID.Visitor);

    private static readonly Encounter Caravan = new(
        Kind.Caravan,
        isDue: day => day % 3 == 0,
        roll: () => ID.Caravan,
        message: "A band of nomads is setting up camp nearby...");

    private static readonly Encounter Survivor = new(
        Kind.Survivor,
        isDue: _ => Random.Range(0, 100) < 70,
        roll: () => Survivors[Random.Range(0, Survivors.Length)]);

    /// <summary>Daytime travellers who ask for goods and pay for them.</summary>
    private static readonly ID[] Petitioners =
    {
        ID.FamishedBeggar, ID.ScrapTinker, ID.ShrineHermit, ID.Hunter,
    };

    private static readonly Encounter Petitioner = new(
        Kind.Petitioner,
        isDue: _ => Random.Range(0, 100) < 50,
        roll: () => Petitioners[Random.Range(0, Petitioners.Length)]);

    // Order matters: keeping the old subscriber order (visitor, caravan, survivor)
    // preserves the random stream; petitioners roll last so they don't shift it.
    private static readonly Encounter[] All = { Visitor, Caravan, Survivor, Petitioner };

    public static void Subscribe() => Environment.DayTriggered += OnDay;

    private static void OnDay(int day)
    {
        if (Main.PlayerInfo == null || Main.PlayerInfo.Destroyed) return;

        foreach (Encounter encounter in All)
        {
            if (encounter.IsActive) continue;
            if (encounter.IsDue(day)) encounter.Spawn();
        }
    }

    /// <summary>Lets a fresh encounter of the same kind roll as soon as the current one is gone.</summary>
    public static void MarkLeft(Kind kind)
    {
        foreach (Encounter encounter in All)
            if (encounter.Type == kind) encounter.MarkLeft();
    }
}
