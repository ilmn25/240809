using Mirror;

public struct PlanterStateMessage : NetworkMessage
{
    public string uid;
    public bool planted;
    public bool watered;
    public bool grown;
    public int harvestId;
    public int harvestMin;
    public int harvestMax;
    public int growAtDay;
}

public struct PlanterRelayMessage : NetworkMessage
{
    public string uid;
    public bool planted;
    public bool watered;
    public bool grown;
    public int harvestId;
    public int harvestMin;
    public int harvestMax;
    public int growAtDay;
}

public static class PlanterSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkServer.ReplaceHandler<PlanterRelayMessage>(OnServerRelay, false);
        NetworkClient.ReplaceHandler<PlanterStateMessage>(OnClientState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<PlanterRelayMessage>();
        NetworkClient.UnregisterHandler<PlanterStateMessage>();
        _registered = false;
    }

    public static void Send(PlanterMachine planter, PlanterInfo info)
    {
        if (NetworkServer.active)
        {
            NetworkServer.SendToReady(new PlanterStateMessage
            {
                uid = planter.Info.uid,
                planted = info.IsPlanted,
                watered = info.IsWatered,
                grown = info.IsGrown,
                harvestId = (int)info.HarvestID,
                harvestMin = info.HarvestMin,
                harvestMax = info.HarvestMax,
                growAtDay = info.GrowAtDay,
            });
        }
        else if (NetworkClient.isConnected)
        {
            NetworkClient.Send(new PlanterRelayMessage
            {
                uid = planter.Info.uid,
                planted = info.IsPlanted,
                watered = info.IsWatered,
                grown = info.IsGrown,
                harvestId = (int)info.HarvestID,
                harvestMin = info.HarvestMin,
                harvestMax = info.HarvestMax,
                growAtDay = info.GrowAtDay,
            });
        }
    }

    private static void OnServerRelay(NetworkConnectionToClient conn, PlanterRelayMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!TryGet(msg.uid, out PlanterMachine planter)) return;

        if (planter.ApplyState(msg.planted, msg.watered, msg.grown, (ID)msg.harvestId, msg.harvestMin, msg.harvestMax, msg.growAtDay))
            planter.SwingFromInteraction();

        NetworkServer.SendToReady(new PlanterStateMessage
        {
            uid = msg.uid,
            planted = msg.planted,
            watered = msg.watered,
            grown = msg.grown,
            harvestId = msg.harvestId,
            harvestMin = msg.harvestMin,
            harvestMax = msg.harvestMax,
            growAtDay = msg.growAtDay,
        });
    }

    private static void OnClientState(PlanterStateMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!TryGet(msg.uid, out PlanterMachine planter)) return;

        if (planter.ApplyState(msg.planted, msg.watered, msg.grown, (ID)msg.harvestId, msg.harvestMin, msg.harvestMax, msg.growAtDay))
            planter.SwingFromInteraction();
    }

    private static bool TryGet(string uid, out PlanterMachine planter)
    {
        planter = null;
        if (!Info.Dictionary.TryGetValue(uid, out Info info)) return false;
        planter = info.Machine as PlanterMachine;
        return planter != null;
    }
}
