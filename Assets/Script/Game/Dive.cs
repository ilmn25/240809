using Mirror;

public static class Dive
{
    public const int BaseQuota = 5 * Trade.CopperPerSilver;

    public static DivingBellInfo Bell;
    public static bool Resolved;
    public static bool LastExtracted;
    public static int LastCargo;
    public static bool QuotaMissed;

    public static int Cargo => ValueOf(Bell?.Storage);
    public static bool CanLeave => Bell != null && !Resolved && Main.InGameplay && !Environment.IsNightTime;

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
    public static void Fail() => Resolve(false);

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
        if (Save.Inst != null)
        {
            Saves.DeleteSave(Save.Inst.id);
            Save.Inst.id = null;
        }
        BroadcastResult(extracted, cargo, quotaMissed);
        ShowResult(extracted, cargo, quotaMissed);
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
        if (Save.Inst != null) Save.Inst.id = null;
        GUIMain.GUIMenu?.ShowDeath();
    }
}

public struct DiveResultMessage : NetworkMessage
{
    public bool extracted;
    public int cargo;
    public bool quotaMissed;
}
