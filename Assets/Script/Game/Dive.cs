using System;
using System.Collections;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public static class Dive
{
    public const int BaseQuota = 1000;
    public const float DiveBankFeeRate = 0.25f;
    public const float CriticalPenaltyRate = 0.5f;
    public const float HubBankFeeRate = 0.10f;

    public static DivingBellInfo Bell;
    public static bool Resolved;
    public static bool LastExtracted;
    public static int LastCargo;
    public static bool QuotaMissed;

    private static int _reportDay;
    private static int _reportProgress;
    private static int _reportQuota;
    private static int _reportCredit;

    public static bool InDive => Save.Inst != null && Save.Inst.current == GenType.Abyss;

    public static int Cargo => CollectionBell.Cargo;

    /// <summary>Banked quota progress plus unbanked collection-bell cargo while the dive is unresolved.</summary>
    public static int QuotaProgress => Save.Inst == null ? 0
        : Save.Inst.QuotaProgress + (!Resolved ? Cargo : 0);
    public static bool CanLeave => InDive && Bell != null && !Resolved && Main.InGameplay;

    public static float BankFeeRate => InDive ? DiveBankFeeRate : HubBankFeeRate;
    public static int BankFee => Mathf.RoundToInt(Cargo * BankFeeRate);
    public static int BankValue => Cargo - BankFee;

    /// <summary>Host: banks the collection bell's cargo minus the bank fee and pending penalty, and empties it.</summary>
    public static int BankCargo()
    {
        if (Cargo <= 0 || Save.Inst == null) return 0;
        float penalty = Mathf.Clamp01(Save.Inst.PayoutPenalty);
        Save.Inst.PayoutPenalty = 0f;
        int payout = Mathf.RoundToInt(BankValue * (1f - penalty));
        ClearCargo();
        Save.Inst.Bank(payout);
        return payout;
    }

    private static void ClearCargo()
    {
        foreach (CollectionBellInfo bell in CollectionBell.Bells)
        {
            Storage storage = bell.Storage;
            if (storage?.List == null) continue;
            foreach (ItemSlot slot in storage.List) slot.clear();
            storage.NotifyChanged();
        }
    }

    public static void Reset()
    {
        _boarding = false;
        PlayerMachine.ClearRally();
        Bell = null;
        CollectionBell.Reset();
        BroadcastBell.Reset();
        BellSignal.Reset();
        Resolved = false;
        LastExtracted = false;
        LastCargo = 0;
        QuotaMissed = false;
    }

    /// <summary>Extraction: banks the cargo and ends the landing.</summary>
    public static void Leave()
    {
        if (!CanLeave) return;
        if (Helper.IsHost()) BeginBoarding(() => Resolve(true));
        else Intents.Send(IntentKind.LeaveDive, 0);
    }

    /// <summary>Host side of <see cref="Leave"/>, relayed from a client intent.</summary>
    public static void ServerLeave()
    {
        if (!CanLeave) return;
        BeginBoarding(() => Resolve(true));
    }

    private static bool _boarding;

    private static void BeginBoarding(Action depart)
    {
        if (_boarding || Scene.Busy) return;
        _boarding = true;
        _ = new CoroutineTask(BoardingSequence(depart));
    }

    private static IEnumerator BoardingSequence(Action depart)
    {
        yield return Scene.GatherPartyOnPlatform();
        _boarding = false;
        if (Scene.PartyBoarded) depart();
    }

    /// <summary>Party wiped or bell destroyed: ends the landing and loses the unbanked cargo.</summary>
    public static void Fail()
    {
        if (!InDive) return;
        Resolve(false);
    }

    /// <summary>Bell destroyed: leaves the dive as an extraction and docks the next payout.</summary>
    public static void CriticalFailure()
    {
        if (!InDive || Resolved) return;
        if (!Helper.IsHost()) return;
        Save.Inst.PayoutPenalty = CriticalPenaltyRate;
        BroadcastBell.PendingDestroyed = true;
        Resolve(true);
    }

    /// <summary>Host: leaves the ship hub for the chosen destination on a freshly generated dive world.</summary>
    public static void Launch(Destination destination)
    {
        if (Scene.Busy || !Helper.IsHost() || !World.IsHub || World.IsPort || Save.Inst == null) return;
        if (!Save.Inst.IsUnlocked(destination)) return;
        if (!Save.Inst.CanAfford(destination.Cost)) return;

        bool umbra = Destinations.HasUmbra(destination);
        Save.Inst.Spend(destination.Cost);
        Save save = Save.Inst;
        save.SetDestination(destination);
        save.umbra = umbra;
        WeatherPhenomena weather = destination.CurrentWeather;
        if (umbra) weather |= WeatherPhenomena.Umbra;
        Weather.Set(weather);
        Saves.SaveGameNow();
        Scene.SwitchWorld(GenType.Abyss, fullSaveToClients: true, resetDestination: true);
    }

    /// <summary>Leaves the starting port for the ship hub, the first time the ship sails.</summary>
    public static void DepartPort()
    {
        if (Scene.Busy || Save.Inst == null || !World.IsPort) return;
        if (Helper.IsHost()) BeginBoarding(SwitchToHub);
        else Intents.Send(IntentKind.DepartPort, 0);
    }

    private static void Resolve(bool extracted)
    {
        if (Resolved) return;

        int payout = 0;
        bool quotaMissed = false;
        if (Helper.IsHost() && Save.Inst != null)
        {
            Ship.Capture();
            if (extracted) payout = BankCargo();
            quotaMissed = Save.Inst.CompleteDay();
        }
        if (quotaMissed) DeleteMissedSave();
        BroadcastResult(extracted, payout, quotaMissed);
        ShowResult(extracted, payout, quotaMissed);
    }

    public static void QuotaDeadlineFailed()
    {
        if (!Helper.IsHost() || Save.Inst == null || Resolved || !World.IsHub || Scene.Busy) return;
        _reportDay = Save.Inst.day;
        _reportProgress = Save.Inst.QuotaProgress;
        _reportQuota = Save.Inst.Quota;
        _reportCredit = Save.Inst.Credit;
        if (!Save.Inst.CompleteDay()) return;
        DeleteMissedSave();
        BroadcastResult(false, 0, true);
        ShowResult(false, 0, true);
    }

    private static void DeleteMissedSave()
    {
        Saves.DeleteSave(Save.Inst.id);
        Save.Inst.id = null;
    }

    public static void DepartBells()
    {
        if (!Helper.IsHost()) return;
        if (Bell?.Machine is DivingBellMachine bellMachine) bellMachine.StartChainShuffle();
        PullUpBells();
    }

    private static void PullUpBells()
    {
        BroadcastBell.PullUp(false);
    }

    private const int StowawayCount = 2;

    private static readonly List<MobInfo> Stowaways = new List<MobInfo>();

    /// <summary>Host: up to two pad hostiles ride the extraction up into the hub.</summary>
    public static void CaptureStowaways()
    {
        Stowaways.Clear();
        if (Save.Inst == null) return;
        foreach (EntityMachine machine in EntityDynamicLoad.ActiveEntities)
        {
            if (machine?.Info is not MobInfo mob || mob.Destroyed || mob.IsNonHostile) continue;
            if (mob.HitboxType != HitboxType.Enemy && !mob.HostileToPlayers) continue;
            if (Ship.OnPlatform(mob.position) && Stowaways.Count < StowawayCount) Stowaways.Add(mob);
        }
    }

    public static void SpawnStowaways(Vector3 position)
    {
        foreach (MobInfo mob in Stowaways)
        {
            if (mob == null || mob.Destroyed) continue;
            mob.position = position;
            if (mob.Machine == null) Entity.SpawnFromInfo(mob, true);
            mob.Machine.transform.position = position;
        }
        Stowaways.Clear();
    }

    private static void ReturnToHub()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;
        RefillParty();
        SwitchToHub();
    }

    private static void SwitchToHub()
    {
        Ship.Capture();
        Scene.SwitchWorld(GenType.Ship, null, fullSaveToClients: true, onSwitched: () => Saves.SaveGameNow(), resetDestination: true);
    }

    private static void RefillParty()
    {
        Save save = Save.Inst;
        save.players.RemoveAll(p => p == null || p.Destroyed);
        Vector3 spawn = World.Get(GenType.Ship).SpawnPoint;
        while (save.players.Count < Save.PartySize)
            save.players.Add(Save.NewPlayer(save.players.Count, spawn));
    }

    public static void RegisterHandlers() => NetworkClient.ReplaceHandler<DiveResultMessage>(OnClientResult, false);
    public static void UnregisterHandlers() => NetworkClient.UnregisterHandler<DiveResultMessage>();

    private static void BroadcastResult(bool extracted, int cargo, bool quotaMissed)
    {
        if (!Helper.IsHost() || Main.SceneMode != SceneMode.Game) return;
        NetworkServer.SendToAll(new DiveResultMessage
        {
            extracted = extracted,
            cargo = cargo,
            quotaMissed = quotaMissed,
            day = _reportDay,
            quotaProgress = _reportProgress,
            quota = _reportQuota,
            credit = _reportCredit,
        });
    }

    private static void OnClientResult(DiveResultMessage msg)
    {
        if (Resolved) return;
        _reportDay = msg.day;
        _reportProgress = msg.quotaProgress;
        _reportQuota = msg.quota;
        _reportCredit = msg.credit;
        ShowResult(msg.extracted, msg.cargo, msg.quotaMissed);
    }

    private static void ShowResult(bool extracted, int cargo, bool quotaMissed)
    {
        Resolved = true;
        LastExtracted = extracted;
        LastCargo = cargo;
        QuotaMissed = quotaMissed;
        if (quotaMissed)
        {
            BarkModule.QuotaFailed();
            if (World.IsHub)
                Scene.DiveOutDeath(DiveRecord.GenerateRun(_reportDay, _reportProgress, _reportQuota, _reportCredit));
            else
                GUIMain.GUIMenu?.ShowDeath();
            return;
        }
        BarkModule.Notify(extracted
            ? $"Extracted {Trade.Format(cargo)}. Banked."
            : "The party was lost. Cargo lost.", BarkModule.WarnColor);
        if (Save.Inst != null) Save.Inst.phenomena = WeatherPhenomena.Clear;
        ReturnToHub();
    }
}

public struct DiveResultMessage : NetworkMessage
{
    public bool extracted;
    public int cargo;
    public bool quotaMissed;
    public int day;
    public int quotaProgress;
    public int quota;
    public int credit;
}
