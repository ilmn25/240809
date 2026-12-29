using System;
using System.Collections;
using UnityEngine;

[System.Serializable]
public class DynamicInfo : Info
{
    public DynamicInfo() { updateMode = UpdateMode.Everyone; Flammable = true; }
    private const int KnockbackInterval = 3;
    private const float HitFlashTime = 0.1f;
    private static readonly Color HitFlashColor = new Color(1f, 0.3f, 0.25f);
    public HitboxType HitboxType;
    /// <summary>True for friendly NPCs (merchant, guide, bound NPC). Enemies will
    /// target and damage them, and they flee when attacked; a friendly attack only
    /// shoves them.</summary>
    public bool IsNPC;
    /// <summary>True for pets (dog, horse). Party members can never harm them.</summary>
    public bool IsPet;
    public ID CharSprite = ID.Null;
    public SfxID HitSfx = SfxID.HitMob;
    public SfxID DeathSfx = SfxID.DeathPlayer; 
    public float KnockBackResistance = 1;
    public virtual float KnockbackDealt => 1f;
    public virtual float AttackCooldownMultiplier => 1f;
     
    public float SpeedLogic = 5;
    public float SpeedGround = 5;
    public float SpeedAir = 10;  
    public float SpeedModifier = 1;  
    [NonSerialized] private float _statusSpeedMultiplier;
    /// <summary>Speed multiplier owned by StatusEffectModule (slow/haste). Kept apart
    /// from SpeedModifier, which AI states rewrite directly while swinging/consuming.
    /// Reads as 1 until something sets it, so unserialized instances are unaffected.</summary>
    public float StatusSpeedMultiplier
    {
        get => _statusSpeedMultiplier > 0f ? _statusSpeedMultiplier : 1f;
        set => _statusSpeedMultiplier = value;
    }
    /// <summary>Total speed multiplier from every source.</summary>
    public float EffectiveSpeedModifier => SpeedModifier * StatusSpeedMultiplier;
    public float Gravity = -40f;
    public float JumpVelocity = 10f;
    public bool CanFly = false;
    
    public int Health; 
    public int HealthMax;
    public int Defense; 
    public int Iframes = 5;
    public float AccelerationTime = 0.3f;
    public float DecelerationTime = 0.08f;
    
    public const float EntityCollisionRadius = 0.25f; 
    [NonSerialized] public int KnockbackCounter = 0;
    
    [NonSerialized] public Transform Sprite;
    [NonSerialized] public Animator Animator;
    [NonSerialized] public Transform SpriteChar;
    [NonSerialized] public SpriteRenderer SpriteCharRenderer;
    [NonSerialized] public bool HasTalked;
    [NonSerialized] public Transform SpriteToolTrack;
    [NonSerialized] public Transform SpriteToolEffect;
    [NonSerialized] public Transform SpriteTool;
    [NonSerialized] public SpriteRenderer SpriteToolRenderer;
 
    [NonSerialized] protected int IframesCurrent;
    [NonSerialized] private CoroutineTask _hitFlash;
 
    public const int FallDamage = 2;
    [NonSerialized] public Vector3 Velocity = Vector3.zero;
    [NonSerialized] public bool IsGrounded = false;
    [NonSerialized] public bool Burrowing = false;
    [NonSerialized] public Vector3 LastGroundPosition;
    [NonSerialized] public Vector3 Direction = Vector3.zero;
    [NonSerialized] public Vector3 TargetPointPosition; 
    [NonSerialized] public Vector3 TargetScreenDir;
    [NonSerialized] public float SpeedCurrent;
    [NonSerialized] public float SpeedTarget = 10;

    private static readonly Collider[] ColliderArray = new Collider[3]; 
    private static readonly ID[] OrganDrops = { ID.OrganIntestines, ID.OrganStomach, ID.OrganSkull, ID.OrganLimb, ID.OrganRibcage, ID.OrganBrain, ID.OrganBone, ID.OrganTeeth, ID.OrganLiver };

    protected virtual void OnHit(Projectile projectile) { } 
    protected virtual void OnUpdate() {
        if (Machine)
        {
            position = Machine.transform.position;
            if (Helper.IsHost())
            {
                // On the host: entity is in render range if ANY player is close enough.
                // Remote clients see entities near them, so those entities must use full
                // physics to avoid teleporting (abstract movement snaps to TargetPointPosition).
                Vector3Int chunkCoord = World.GetChunkCoordinate(position);
                IsInRenderRange = Scene.AnyPlayerInChunkRange(chunkCoord, Scene.RenderDistance);
            }
            else
            {
                IsInRenderRange = SpriteCharRenderer.isVisible && MapLoad.ActiveChunks.ContainsKey(World.GetChunkCoordinate(position));
            }
        }

        if (!IsInRenderRange)
        {
            KnockbackCounter = 0;
            return;
        }

        if (KnockbackCounter != KnockbackInterval)
        {
            KnockbackCounter++;
            return;
        }
        KnockbackCounter = 0;
        
        int hitCount = Physics.OverlapSphereNonAlloc(Machine.transform.position, EntityCollisionRadius, ColliderArray, Main.MaskEntity);
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = ColliderArray[i];

            if (col.gameObject == Machine.gameObject || col.gameObject.layer != Main.IndexSemiCollide)
                continue;
            
            if (Main.Player && col.gameObject == Main.Player)
                KnockBack(col.transform.position, KnockBackResistance, true);
            else if (Main.Player && Machine.gameObject == Main.Player)
                KnockBack(col.transform.position, 2 * KnockBackResistance, true);
            else
                KnockBack(col.transform.position, 1.3f * KnockBackResistance, true);
            break; 
        }
    } 

    public override void Initialize()
    { 
        Sprite = Machine.transform.Find("Sprite");
        Animator = Sprite.GetComponent<Animator>();
        SpriteChar = Sprite.Find("Char");
        SpriteCharRenderer = SpriteChar.GetComponent<SpriteRenderer>();
        SpriteToolTrack = Sprite.transform.Find("ToolTrack");
        SpriteToolEffect = SpriteToolTrack.Find("ToolEffect");
        SpriteTool = SpriteToolTrack.Find("Tool").Find("ToolOffset");
        SpriteToolRenderer = SpriteTool.GetComponent<SpriteRenderer>(); 
        Burrowing = false;
        LastGroundPosition = Machine.transform.position;
    }

    private void FlashHit()
    {
        if (this is PlayerInfo) return;
        _hitFlash?.Stop();
        SpriteCharRenderer.color = HitFlashColor;
        _hitFlash = new CoroutineTask(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        float elapsed = 0f;
        while (elapsed < HitFlashTime)
        {
            elapsed += Time.deltaTime;
            float intensity = 1f - elapsed / HitFlashTime;
            SpriteCharRenderer.color = Color.Lerp(Color.white, HitFlashColor, intensity * intensity);
            yield return null;
        }
        SpriteCharRenderer.color = Color.white;
    }

    public override void Update()
    { 
        OnUpdate();
        if (IframesCurrent > 0) IframesCurrent--; 
    }   
    
    protected virtual int AbsorbDamage(int damage) => damage;

    protected virtual bool TryEvade() => false;

    /// <summary>The single health-loss path: applies the change and floats its marker.</summary>
    public virtual void ApplyDamage(int amount, bool crit = false)
    {
        if (amount <= 0) return;
        Health -= amount;
        FloatingText.ShowDamage(Machine.transform.position + Vector3.up * 0.9f, amount, crit, this is PlayerInfo, uid);
        RefreshHealthBar();
    }

    /// <summary>The single heal path: applies the change and floats its marker.</summary>
    public void ApplyHeal(int amount)
    {
        if (amount <= 0 || Health >= HealthMax) return;
        int healed = Mathf.Min(HealthMax, Health + amount) - Health;
        Health += healed;
        FloatingText.ShowHeal(Machine.transform.position + Vector3.up * 0.9f, healed);
        RefreshHealthBar();
    }

    public void FallBackToGround()
    {
        Vector3 target = LastGroundPosition;
        if (World.Inst != null && !World.IsInWorldBounds(target))
            target = World.Inst.SpawnPoint;
        Velocity = Vector3.zero;
        position = target;
        Machine.transform.position = target;
        if (Health > 0) ApplyDamage(FallDamage);
    }

    private void RefreshHealthBar()
    {
        if (Main.PlayerInfo == this) GUIBar.Update();
    }

    public override bool OnHitInternal(Projectile projectile)
    { 
        if (IframesCurrent != 0) return false;
        // Entities at 0 HP are down/dead and cannot be hit.
        if (Health <= 0) return false;
        switch (projectile.TargetHitBoxType)
        {
            case HitboxType.Player: // enemy attacks hit any player (controlled or AI ally) or friendly NPC
                if (this is not PlayerInfo && !IsNPC) return false;
                break;
            case HitboxType.Friendly: // enemy kill friendly 
                if (HitboxType == HitboxType.Enemy) return false;
                break;
            case HitboxType.Enemy: // player only kill enemy
                if (HitboxType == HitboxType.Friendly) return false;
                if (HitboxType == HitboxType.Passive) return false;
                break;
            case HitboxType.Passive: // friendly hit enemy and passive 
                if (HitboxType == HitboxType.Friendly) return false;
                break;
        }
        IframesCurrent = Iframes; 
        projectile.SourceInfo.SwingConnected = true;
        if (TryEvade())
        {
            FloatingText.ShowEvade(Machine.transform.position + new Vector3(0, 0.9f, 0));
            return true;
        }
        Audio.PlaySFX(HitSfx, Machine.transform.position);
        if (IgnoresFriendlyHit(projectile.SourceInfo))
        {
            Machine.GetModule<BarkModule>()?.OnHurt();
            Shove(projectile);
            OnHit(projectile);
            return true;
        }
        int damage = projectile.GetDamage(out bool crit) - Defense;
        damage = AbsorbDamage(damage);
        ApplyDamage(damage, crit);
        if (HitboxType == HitboxType.Enemy && projectile.SourceInfo is PlayerInfo player)
            Xp.EnemyHit(player, damage);
        FlashHit();
        Shove(projectile);
        if (Main.PlayerInfo != null && projectile.SourceInfo == Main.PlayerInfo)
        {
            if (crit && damage > 0)
            {
                Particle.Create(Machine.transform.position + new Vector3(0, 0.6f, 0), Particles.Spark, true);
                ScreenShake.Crit();
                HitStop.Crit();
            }
            else ScreenShake.Hit();
        }
        if (Health <= 0 && Main.PlayerInfo != null && projectile.SourceInfo == Main.PlayerInfo)
        {
            ScreenShake.Kill();
            HitStop.Kill();
        }
        bool blackBlood = HitboxType == HitboxType.Enemy;
        Particle.Create(Machine.transform.position + new Vector3(0, 0.5f, 0), blackBlood ? Particles.BloodBlack : Particles.BloodRed, false);
        if (Helper.IsHost())
        {
            Entity.SpawnItem(blackBlood ? ID.BloodBlack : ID.BloodRed, Machine.transform.position, stackOnSpawn: false);
            Vector3 organPosition = Machine.transform.position + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, 0f);
            Entity.SpawnItem(OrganDrops[UnityEngine.Random.Range(0, OrganDrops.Length)], organPosition, stackOnSpawn: false);
        }
        // Only a human-controlled player acquires a target from hitting something;
        // AI-controlled players keep the target their brain assigned.
        projectile.SourceInfo.AcquireTarget(this);
        if (Helper.IsHost() && projectile.Info.HitEffect != null &&
            (!projectile.Info.HitEffectOnCrit || crit))
            Machine?.GetModule<StatusEffectModule>()?.Apply(projectile.Info.HitEffect);
        OnHit(projectile);
        return true;
    }
    public void KnockBack(Vector3 position, float force, bool isAway)
    {
        position.y = Machine.transform.position.y;
        Vector3 direction = (isAway? Machine.transform.position - position : Machine.transform.position + position).normalized * force;
        Velocity = new Vector3(direction.x, Velocity.y, direction.z);
    }

    /// <summary>True when a friendly attack cannot harm this entity: a friendly NPC or a
    /// pet is only shoved back by one, never damaged, bled, ignited or statused. Enemy
    /// attacks still hurt it.</summary>
    public bool IgnoresFriendlyHit(MobInfo attacker) =>
        (IsNPC || IsPet) && attacker != null && attacker.HitboxType != HitboxType.Enemy;

    /// <summary>Other players, friendly NPCs and pets never take a hostile status
    /// (burning, etc.) from a friendly source.</summary>
    public bool IgnoresFriendlyStatus(MobInfo attacker) =>
        IsNonHostile && attacker.HitboxType != HitboxType.Enemy;

    public bool IsNonHostile =>
        IsNPC || IsPet || this is PlayerInfo;

    /// <summary>Pushes the entity away from the hit. A friendly NPC in the middle of a
    /// conversation stays put.</summary>
    private void Shove(Projectile projectile)
    {
        if (IsNPC && Machine.IsInteracting) return;
        KnockBack(projectile.transform.position, projectile.GetKnockback() * projectile.SourceInfo.KnockbackDealt * KnockBackResistance, true);
    }

    public override string ToString()
    {
        return $"Attacking: {Helper.ToDisplayName(id)} | HP {Health}/{HealthMax}";
    }
}