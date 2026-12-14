using System.Collections;
using Mirror;
using UnityEngine;

/// <summary>Single scheduler for all outbound sync traffic. Host replication runs in a fixed
/// order every tick (entities → items → players → effects); remote clients send their input batch.</summary>
public static class NetTick
{
    private static CoroutineTask _loop;

    public static void Start()
    {
        if (!Application.isPlaying || _loop != null) return;
        _loop = new CoroutineTask(Loop());
    }

    private static IEnumerator Loop()
    {
        float nextPlayer = 0f, nextEntity = 0f, nextItem = 0f, nextEffect = 0f;
        while (true)
        {
            yield return null;
            float now = Time.time;
            if (NetworkServer.active)
            {
                if (now >= nextEntity) { nextEntity = now + EntitySync.BroadcastInterval; EntitySync.SendBatch(); }
                if (now >= nextItem) { nextItem = now + ItemSync.BroadcastInterval; ItemSync.SendBatch(); }
                if (now >= nextPlayer) { nextPlayer = now + PlayerSync.BroadcastInterval; PlayerSync.SendPlayerBatch(); }
                if (now >= nextEffect) { nextEffect = now + EffectSync.BroadcastInterval; EffectSync.SendBatch(); }
            }
            else if (NetworkClient.isConnected && now >= nextPlayer)
            {
                nextPlayer = now + PlayerSync.ClientSendInterval;
                PlayerSync.SendClientPlayerBatch();
            }
        }
    }
}
