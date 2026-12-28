using System;
using UnityEngine;

[System.Serializable]
public class EnemyInfo : MobInfo
{
    private const float CoinDropChance = 0.25f;
    private const float CoinValueMinMultiplier = 0.075f;
    private const float CoinValueMaxMultiplier = 0.25f;
    private const float HeartDropChance = 0.15f;
    private const float StuckRecoverTime = 4f;
    private const int StuckBlinkDistance = 6;

    /// <summary>Raised when an enemy dies, with the killed enemy's id.</summary>
    public static event System.Action<EnemyInfo> Killed;

    /// <summary>Hunts the world's party across any distance (raid waves). Such an enemy
    /// never drops its assigned target and re-scans far beyond its own alert range.</summary>
    [NonSerialized] private bool _relentless;
    public bool Relentless
    {
        get => _relentless;
        set
        {
            _relentless = value;
            if (value) HostileToPlayers = true;
        }
    }

    /// <summary>Bosses never flinch: hits don't stagger them into MobHit, they keep
    /// their attack pattern running so a fast weapon can't lock them down.</summary>
    public bool Boss;

    public void Hunt(PlayerInfo player)
    {
        Relentless = true;
        Target = player;
    }

    [NonSerialized] private float _stuckTime;

    public override void Initialize()
    {
        base.Initialize();
        Health = HealthMax;
        HitboxType = HitboxType.Enemy;
        targetHitboxType = HitboxType.Player; 
        ActionType = IActionType.Hit;
        Relentless = false;
        _stuckTime = 0f;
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
            Xp.Enemy(position, HealthMax, Boss);
            SpriteDebris.Spawn(SpriteCharRenderer);
            Destroy();
            Audio.PlaySFX(DeathSfx, position);
        }
        RecoverIfStuck();
    }

    private void RecoverIfStuck()
    {
        if (!Relentless || !Helper.IsHost() || Health <= 0 || Target == null)
        {
            _stuckTime = 0f;
            return;
        }
        if (PathingStatus != PathingStatus.Stuck || Machine.GetModule<DoorBashModule>()?.IsBashing == true)
        {
            _stuckTime = 0f;
            return;
        }

        _stuckTime += Time.deltaTime;
        if (_stuckTime < StuckRecoverTime) return;
        _stuckTime = 0f;

        Vector3Int cell = SpawnPlacement.Around(Vector3Int.FloorToInt(Target.position), StuckBlinkDistance);
        if (!NavMap.TryFindSurface(ref cell)) return;

        Machine.transform.position = cell;
        position = cell;
        if (Machine.GetState<MobChase>() != null) Machine.SetState<MobChase>();
        else PathingStatus = PathingStatus.Pending;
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
        if (Machine is ILatcher { IsLatched: true }) return;
        if (Boss)
        {
            if (Target == null || Target.Destroyed) Target = projectile.SourceInfo;
            return;
        }
        Retaliate(projectile);
    }
 
}