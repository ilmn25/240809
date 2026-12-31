using Mirror;
using UnityEngine;

public static class Dive
{
    public const int BaseQuota = 1000;
    public const float DiveExtractionFeeRate = 0.25f;
    public const float HubExtractionFeeRate = 0.10f;
    public const string ExtractionFeeName = "Extraction fee";

    public static DivingBellInfo Bell;
    public static bool Resolved;
    public static bool LastExtracted;
    public static int LastCargo;
    public static bool QuotaMissed;

    public static bool InDive => Save.Inst != null && Save.Inst.current == GenType.Abyss;

    public static int Cargo => CollectionBell.Cargo;

    /// <summary>Banked quota progress plus unbanked collection-bell cargo while the dive is unresolved.</summary>
    public static int QuotaProgress => Save.Inst == null ? 0
        : Save.Inst.QuotaProgress + (!Resolved ? Cargo : 0);
    public static bool CanLeave => InDive && Bell != null && !Resolved && Main.InGameplay && !Raid.Active;

    public static float ExtractionFeeRate => InDive ? DiveExtractionFeeRate : HubExtractionFeeRate;
    public static int ExtractionFeePercent => Mathf.RoundToInt(ExtractionFeeRate * 100f);
    public static int ExtractionFee => Mathf.RoundToInt(Cargo * ExtractionFeeRate);
    public static int ExtractValue => Cargo - ExtractionFee;

    /// <summary>Banks the collection bell's cargo at the terminal, skimming the extraction fee.</summary>
    public static int Extract()
    {
        if (Cargo <= 0) return 0;
        int payout = ExtractValue;
        if (CollectionBell.Current?.Machine is CollectionBellMachine bell) bell.Shake();
        if (Helper.IsHost()) BankExtracted();
        else Intents.Send(IntentKind.ExtractCargo, 0);
        return payout;
    }

    /// <summary>Host side of <see cref="Extract"/>, relayed from a client intent.</summary>
    public static void ServerExtract()
    {
        if (CollectionBell.Current?.Machine is CollectionBellMachine bell) bell.Shake();
        BankExtracted();
    }

    /// <summary>Host: banks the collection bell's cargo minus the extraction fee and empties it.</summary>
    public static int BankExtracted()
    {
        if (Cargo <= 0 || Save.Inst == null) return 0;
        int payout = ExtractValue;
        ClearCargo();
        Save.Inst.Bank(payout);
        return payout;
    }

    private static void ClearCargo()
    {
        Storage storage = CollectionBell.HasBell ? CollectionBell.Current.Storage : null;
        if (storage?.List == null) return;
        foreach (ItemSlot slot in storage.List) slot.clear();
        storage.NotifyChanged();
    }

    public static void Reset()
    {
        Bell = null;
        CollectionBell.Reset();
        BroadcastBell.Reset();
        BellSignal.Reset();
        Resolved = false;
        LastExtracted = false;
        LastCargo = 0;
        QuotaMissed = false;
    }

    /// <summary>Surface the bell: banks the cargo and ends the landing.</summary>
    public static void Leave()
    {
        if (!CanLeave) return;
        if (Helper.IsHost()) Resolve(true);
        else Intents.Send(IntentKind.LeaveDive, 0);
    }

    /// <summary>Host side of <see cref="Leave"/>, relayed from a client intent.</summary>
    public static void ServerLeave()
    {
        if (CanLeave) Resolve(true);
    }

    /// <summary>Party wiped or bell destroyed: ends the landing and loses the unbanked cargo.</summary>
    public static void Fail()
    {
        if (!InDive) return;
        Resolve(false);
    }

    /// <summary>Host: leaves the ship hub for the chosen moon on a freshly generated dive world.</summary>
    public static void Launch(Moon moon)
    {
        if (Scene.Busy || !Helper.IsHost() || !World.IsHub || Save.Inst == null) return;
        if (!Save.Inst.IsUnlocked(moon)) return;
        if (!Save.Inst.CanAfford(moon.Cost)) return;

        Save.Inst.Spend(moon.Cost);
        Save save = Save.Inst;
        save.SetMoon(moon);
        Weather.Set(moon.Weathers[UnityEngine.Random.Range(0, moon.Weathers.Length)]);
        Saves.SaveGameNow();
        if (Bell?.Machine is DivingBellMachine bellMachine) bellMachine.StartChainShuffle();
        PullUpBells(false);
        Scene.SwitchWorld(GenType.Abyss, fullSaveToClients: true, resetDestination: true);
    }

    private static void Resolve(bool extracted)
    {
        if (Resolved) return;

        if (Helper.IsHost() && Bell?.Machine is DivingBellMachine bellMachine) bellMachine.StartChainShuffle();
        if (Helper.IsHost()) PullUpBells(false);
        int payout = 0;
        bool quotaMissed = false;
        if (Helper.IsHost() && Save.Inst != null)
        {
            Ship.Capture();
            if (extracted) payout = BankExtracted();
            quotaMissed = Save.Inst.CompleteDay();
        }
        if (quotaMissed)
        {
            Saves.DeleteSave(Save.Inst.id);
            Save.Inst.id = null;
        }
        BroadcastResult(extracted, payout, quotaMissed);
        ShowResult(extracted, payout, quotaMissed);
    }

    private static void PullUpBells(bool fast)
    {
        CollectionBell.PullUp(fast);
        BroadcastBell.PullUp(fast);
    }

    private static void ReturnToHub()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;
        RefillParty();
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
        });
    }

    private static void OnClientResult(DiveResultMessage msg)
    {
        if (!Resolved) ShowResult(msg.extracted, msg.cargo, msg.quotaMissed);
    }

    private static void ShowResult(bool extracted, int cargo, bool quotaMissed)
    {
        Resolved = true;
        LastExtracted = extracted;
        LastCargo = cargo;
        QuotaMissed = quotaMissed;
        if (quotaMissed)
        {
            GUIMain.GUIMenu?.ShowDeath();
            return;
        }
        BarkModule.Notify(extracted
            ? $"Surfaced with {Trade.Format(cargo)}. Banked."
            : "The party was lost. Cargo lost.", BarkModule.WarnColor);
        if (Save.Inst != null) Save.Inst.phenomena = WeatherPhenomena.None;
        ReturnToHub();
    }
}

public struct DiveResultMessage : NetworkMessage
{
    public bool extracted;
    public int cargo;
    public bool quotaMissed;
}
