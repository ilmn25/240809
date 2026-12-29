using Mirror;
using UnityEngine;

public static class Dive
{
    public const int BaseQuota = 5 * Trade.CopperPerSilver;

    public static DivingBellInfo Bell;
    public static bool Resolved;
    public static bool LastExtracted;
    public static int LastCargo;
    public static bool QuotaMissed;

    public static bool InDive => Save.Inst != null && Save.Inst.current == GenType.Abyss;

    public static int Cargo => ValueOf(Bell?.Storage);
    public static bool CanLeave => InDive && Bell != null && !Resolved && Main.InGameplay && !Environment.IsNightTime;

    public static void Reset()
    {
        Bell = null;
        Resolved = false;
        LastExtracted = false;
        LastCargo = 0;
        QuotaMissed = false;
    }

    private static int ValueOf(Storage storage)
    {
        if (storage?.List == null) return 0;

        int total = 0;
        foreach (ItemSlot slot in storage.List)
        {
            if (slot == null || slot.ID == ID.Null || slot.Stack <= 0) continue;
            total += Trade.Worth(slot.ID) * slot.Stack;
        }
        return total;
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
        if (Scene.Busy || !Helper.IsHost() || !World.IsHub || DiveMeta.Inst == null) return;
        if (!DiveMeta.Inst.CanAfford(moon.Cost)) return;

        DiveMeta.Inst.Spend(moon.Cost);
        Ship.Capture();
        Save save = Save.Inst;
        save.seed = UnityEngine.Random.Range(1, 1000000);
        save.SetMoon(moon);
        save.worlds[GenType.Abyss] = new World(GenType.Abyss);
        if (Bell?.Machine is DivingBellMachine bellMachine) bellMachine.StartChainShuffle();
        Scene.SwitchWorld(GenType.Abyss, fullSaveToClients: true);
    }

    private static void Resolve(bool extracted)
    {
        if (Resolved) return;

        int cargo = Cargo;
        bool quotaMissed = false;
        if (Helper.IsHost() && DiveMeta.Inst != null)
        {
            Ship.Capture();
            if (extracted) DiveMeta.Inst.Bank(cargo);
            quotaMissed = DiveMeta.Inst.CompleteLanding();
        }
        if (quotaMissed)
        {
            Saves.DeleteSave(Save.Inst.id);
            Save.Inst.id = null;
        }
        BroadcastResult(extracted, cargo, quotaMissed);
        ShowResult(extracted, cargo, quotaMissed);
    }

    private static void ReturnToHub()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;
        if (Bell?.Machine is DivingBellMachine bellMachine) bellMachine.StartChainShuffle();
        RefillParty();
        Ship.ResetHub();
        Scene.SwitchWorld(GenType.Ship, null, fullSaveToClients: true);
    }

    private static void RefillParty()
    {
        Save save = Save.Inst;
        save.players.RemoveAll(p => p == null || p.Destroyed);
        Vector3 spawn = save.worlds[GenType.Ship].SpawnPoint;
        while (save.players.Count < DiveMeta.PartySize)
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
