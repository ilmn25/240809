using System;
using System.Collections;
using UnityEngine;

/// <summary>Periodically sprays water on nearby planters so crops grow without a bucket.</summary>
public class SprinklerMachine : StructureMachine
{
    private const float WaterRadius = 4f;
    private const float WaterInterval = 1f;
    private const float WarnRadius = 6f;
    private const float WarnInterval = 8f;
    private static readonly WaterSplashProjectileInfo Water = new() { Radius = WaterRadius };

    private float _warnAt;

    public static Info CreateInfo()
    {
        return new SprinklerInfo()
        {
            Health = 100,
            Loot = ID.Sprinkler,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            operationType = OperationType.Mining,
            threshold = 1,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        StartCoroutine(WaterRoutine());
    }

    private IEnumerator WaterRoutine()
    {
        while (gameObject.activeSelf)
        {
            yield return new WaitForSeconds(WaterInterval);
            if (Info.Destroyed) yield break;
            if (!Powered)
            {
                WarnUnpowered();
                continue;
            }
            if (!Helper.IsHost()) continue;
            Projectile.Spawn(transform.position, transform.position + Vector3.up, Water, HitboxType.Passive, null);
        }
    }

    private void WarnUnpowered()
    {
        if (Time.time < _warnAt) return;
        PlayerInfo player = Main.PlayerInfo;
        if (player == null || Vector3.Distance(player.position, transform.position) > WarnRadius) return;
        _warnAt = Time.time + WarnInterval;
        BarkModule.Warn("This sprinkler needs power.");
    }
}

[Serializable]
public class SprinklerInfo : SpriteStructureInfo
{
    protected override string Status => Machine is StructureMachine { Powered: true } ? "Watering" : "No power";
}