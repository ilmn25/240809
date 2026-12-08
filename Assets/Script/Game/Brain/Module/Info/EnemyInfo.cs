using System;
using UnityEngine;

[System.Serializable]
public class EnemyInfo : MobInfo
{
    private const float CoinDropChance = 0.25f;
    private const float CoinValueMinMultiplier = 0.15f;
    private const float CoinValueMaxMultiplier = 0.5f;
    private const float HeartDropChance = 0.15f;

    /// <summary>Raised when an enemy dies, with the killed enemy's id.</summary>
    public static event System.Action<EnemyInfo> Killed;

    /// <summary>Hunts the world's party across any distance (raid waves). Such an enemy
    /// never drops its assigned target and re-scans far beyond its own alert range.</summary>
    [NonSerialized] public bool Relentless;

    public override void Initialize()
    {
        base.Initialize();
        Health = HealthMax;
        HitboxType = HitboxType.Enemy;
        targetHitboxType = HitboxType.Player; 
        ActionType = IActionType.Hit;
        Relentless = false;
    }

    protected override void OnUpdate()
    { 
        base.OnUpdate(); 
        FaceTarget = Target != null;
        SpeedTarget = IsGrounded? SpeedGround : SpeedAir; 
        SpeedTarget *= EffectiveSpeedModifier;
        if (Health <= 0)
        { 
            ID id = ((EntityMachine)Machine).Info.id;
            Vector3 position = Machine.transform.position;
            Killed?.Invoke(this);
            Loot.Gettable(id).Spawn(position, lucky: true);
            DropCoins(position);
            DropHeart(position);
            SpriteDebris.Spawn(SpriteCharRenderer);
            Destroy();
            Audio.PlaySFX(DeathSfx, position);
        }
    }

    private void DropCoins(Vector3 position)
    {
        if (UnityEngine.Random.value > CoinDropChance) return;

        int copper = Mathf.Max(1, (int)(HealthMax * UnityEngine.Random.Range(CoinValueMinMultiplier, CoinValueMaxMultiplier)));
        Trade.SpawnCoins(position, copper);
    }

    private void DropHeart(Vector3 position)
    {
        if (UnityEngine.Random.value > HeartDropChance) return;
        Entity.SpawnItem(ID.Heart, position, stackOnSpawn: false);
    }

    protected override void OnHit(Projectile projectile)
    {
        Retaliate(projectile);
    }
 
}