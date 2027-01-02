using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum PlayerStatus {
        Active,
    Respawn,
    Incapacitated
}
[System.Serializable]
public class PlayerInfo : MobInfo
{
    /// <summary>True for AI-only "delver" entities — a player that is never
    /// controlled by a human. Persists in the save's player list like a party
    /// member but is excluded from control switching, client claims, and the
    /// death handoff.</summary>
    public bool IsDelver;
    public override string HoverTitle =>
        Helper.ToDisplayName(CharSprite != ID.Null ? CharSprite : id);
    /// <summary>True when left click can swing something: a tool in hand.</summary>
    public bool CanAttack => Equipment?.Info.Type == ItemType.Tool;
    /// <summary>True for contracted companions (hired mercenaries, escorts): they follow
    /// and fight, but never pick up loot — the party's share stays with the party.</summary>
    [NonSerialized] public bool CantLoot;
    public Storage Storage;
    public Storage Backpack;
    public float Mana;
    public float Sanity;
    public int Hunger;
    public int HungerMax = 10;
    public float Stamina;
    public float StaminaMaxBonus;
    public float StaminaRegenBonus;
    public float UpgradeSpeedBonus;
    public float UpgradeSpeedMultiplier => 1f + UpgradeSpeedBonus;
    public float StaminaCap => StaminaMax + StaminaMaxBonus + Guard.Stamina(Storage);
    public float SwingSpeedMultiplier => 1f + Guard.SwingSpeed(Storage);
    public float ColdSpeedMultiplier => Weather.Snow ? 1f - ColdSpeedPenalty * (1f - Guard.Warmth(Storage)) : 1f;
    public float WindSpeedMultiplier => Wind.SpeedScale(Direction);
    [NonSerialized] public int GuardCurrent;
    [NonSerialized] public int GuardMax;
    [NonSerialized] public float GuardRechargeAt;
    [NonSerialized] private float _guardAccumulator;

    public const float StaminaMax = 200f;
    private const float StaminaRegenPerSecond = 14f;
    private const float StarvingStaminaRegenScale = 0.25f;
    private const float SwingStaminaCost = 20f;
    private const float ColdSpeedPenalty = 0.35f;
    private const float SwingRegenDelay = 0.75f;
    private const float TiredRecoverStamina = 25f;
    private const float TiredWarningStamina = 30f;
    private const float TiredBlinkStamina = 60f;
    private const float TiredKnockbackScale = 0.5f;
    private const float TiredCooldownMultiplier = 1.6f;
    private const float TiredBlinkRateFast = 3f;
    private const float TiredBlinkRateSlow = 0.8f;
    private const float SweatInterval = 1.2f;
    private const float BleedInterval = 0.6f;
    private const float TiredBlinkStrength = 0.5f;
    private static readonly Color TiredTint = new Color(1f, 0.35f, 0.35f);
    private static readonly Color ExhaustedTint = new Color(0.6f, 0.7f, 0.9f);
    private static readonly StatusEffect Tired = new StatusEffect(
        ID.Tired, EffectType.Slow, duration: 1f, tickInterval: 1f, speedAmount: 0.25f, name: "Tired");
    [NonSerialized] private float _staminaRegenBlockedUntil;
    [NonSerialized] private float _sweatReadyTime;
    [NonSerialized] private float _bleedReadyTime;
    [NonSerialized] private float _tiredBlinkPhase;
    [NonSerialized] private string _statusLine;
    [NonSerialized] public bool IsTired;

    public override float KnockbackDealt => Mathf.Lerp(1f, TiredKnockbackScale, Tiredness);

    public override float AttackCooldownMultiplier => Mathf.Lerp(1f, TiredCooldownMultiplier, Tiredness);

    private float Tiredness => Mathf.InverseLerp(TiredWarningStamina, 0f, Stamina);

    private float BlinkTiredness => Mathf.InverseLerp(TiredBlinkStamina, 0f, Stamina);

    /// <summary>The structure job (tree/rock/door) this player was ordered to do — set when
    /// a human controlling them hits that structure. Kept apart from Target so a dropped or
    /// fight-driven target doesn't erase the job; the ally picks it back up afterwards.</summary>
    [NonSerialized] public StructureInfo WorkOrder;

    /// <summary>The job the player cancelled, so the ally brain doesn't immediately pick the
    /// same job back up from the player we follow.</summary>
    [NonSerialized] public StructureInfo DeclinedWork;

    private const float WellFedThreshold = 0.85f;
    private const float MoveHungerInterval = 45f;
    private float _moveHungerAccumulator;
    private static readonly StatusEffect WellFed = new StatusEffect(
        ID.WellFed, EffectType.Heal, duration: 120f, tickInterval: 10f, amountPerTick: 2, name: "Well Fed");

    public int BaseHealthMax;
    private enum HungerStage { None, I, II, III, IV, V }

    private HungerStage CurrentHungerStage
    {
        get
        {
            if (Hunger <= 0) return HungerStage.V;
            float fraction = (float)Hunger / HungerMax;
            if (fraction < 0.2f) return HungerStage.IV;
            if (fraction < 0.35f) return HungerStage.III;
            if (fraction < 0.5f) return HungerStage.II;
            if (fraction < 0.75f) return HungerStage.I;
            return HungerStage.None;
        }
    }

    private float HungerScale => CurrentHungerStage switch
    {
        HungerStage.I => 0.9f,
        HungerStage.II => 0.8f,
        HungerStage.III => 0.7f,
        HungerStage.IV => 0.5f,
        _ => 1f,
    };

    private const float JumpGraceTime = 0.1f; 
    private const float CoyoteTime = 0.1f; 
    public float AirTime;
    private float _jumpGraceTimer;
    private float _coyoteTimer;
    public PlayerStatus PlayerStatus = PlayerStatus.Respawn;

    [NonSerialized] private List<MobInfo> _latchers = new();
    [NonSerialized] public bool Latched;
    [NonSerialized] public bool Restrained;
    [NonSerialized] public bool Carried;
    [NonSerialized] public float PanicUntil;
    [NonSerialized] private float _fallSpeed;
    private const float FallDamageTime = 0.3f;

    public bool IsLatched => Latched;
    public bool IsRestrained => Restrained;
    public bool IsPanicked => Time.time < PanicUntil;

    /// <summary>Puts the player into spawn protection for a generous number of frames. Used
    /// during world switches so a player whose transform is still at stale coordinates can't
    /// be hurt while the old world's ground is torn down and the new one loads. The player
    /// keeps control, so a landing or extraction sequence never interrupts movement.</summary>
    public void GrantWorldSwitchProtection(int frames = 600)
    {
        PlayerStatus = PlayerStatus.Respawn;
        IframesCurrent = Mathf.Max(IframesCurrent, frames);
    }

    /// <summary>Ends world-switch spawn protection early once the player has been
    /// safely placed at the destination spawn (revives to full health/control).</summary>
    public void EndWorldSwitchProtection()
    {
        if (PlayerStatus == PlayerStatus.Respawn)
            Revive();
    }

    public override void Initialize()
    { 
        base.Initialize(); 
        if (_latchers == null) _latchers = new List<MobInfo>();
        else _latchers.Clear();
        Latched = false;
        Restrained = false;
        Carried = false;
        PanicUntil = 0f;
        AirTime = 0f;
        _fallSpeed = 0f;
        IframesCurrent = 150;
        Storage.info = this;
        if (Backpack == null) Backpack = new Storage(18) { Limited = true };
        Backpack.info = this;
        if (BaseHealthMax <= 0) BaseHealthMax = HealthMax;

        IEnumerator HungerClock()
        {
            while (!Destroyed)
            {
                yield return new WaitForSeconds(120);
                if (Hunger <= 0)  
                {
                    ApplyDamage(2);
                    Audio.PlaySFX(SfxID.HitPlayer, position);
                }
                else Hunger--; 
                GUIBar.Update();
            } 
        }
        _ = new CoroutineTask(HungerClock());

        IEnumerator TorchClock()
        {
            while (!Destroyed)
            {
                yield return new WaitForSeconds(1);
                ItemSlot held = Equipment;
                if (PlayerStatus != PlayerStatus.Active || !IsOwner() || !Torch.IsLit(held)) continue;
                held.Durability--;
                if (held.Durability <= 0)
                {
                    held.clear();
                    SetEquipment(null);
                }
                Storage?.NotifyChanged();
            }
        }
        _ = new CoroutineTask(TorchClock());
    }

    public bool AttachLatcher(MobInfo latcher)
    {
        if (!Helper.IsHost() || latcher == null || latcher.Destroyed || Machine == null) return false;
        if (PlayerStatus != PlayerStatus.Active || Health <= 0) return false;
        bool wasRestrained = Restrained;
        if (!_latchers.Contains(latcher)) _latchers.Add(latcher);
        RefreshLatchState();
        if (Restrained && !wasRestrained) CancelTarget();
        return true;
    }

    public void DetachLatcher(MobInfo latcher)
    {
        if (!Helper.IsHost() || latcher == null) return;
        if (!_latchers.Remove(latcher)) return;
        RefreshLatchState();
    }

    public void ReleaseLatches()
    {
        if (!Helper.IsHost() || !Latched) return;
        MobInfo[] latchers = _latchers.ToArray();
        _latchers.Clear();
        Latched = false;
        Restrained = false;
        Carried = false;
        foreach (MobInfo latcher in latchers)
            (latcher?.Machine as ILatcher)?.Release();
    }

    public void SwingOffLatches()
    {
        if (!IsLatched) return;
        if (Helper.IsHost()) ReleaseLatches();
        else PlayerSync.SendLatchSwing(uid);
    }

    /// <summary>Damage from an attached latcher: hurts the victim without breaking the latch.</summary>
    public void ApplyLatchDamage(int amount)
    {
        if (!Helper.IsHost()) return;
        base.ApplyDamage(amount);
    }

    /// <summary>Host-side: makes an AI party member bolt in a random direction for a while.
    /// Any damage ends the panic early (see ApplyDamage).</summary>
    public void Panic(float duration)
    {
        if (!Helper.IsHost()) return;
        if (PlayerStatus != PlayerStatus.Active || Health <= 0) return;
        PanicUntil = Mathf.Max(PanicUntil, Time.time + duration);
    }

    public void ClearPanic() => PanicUntil = 0f;

    private void RefreshLatchState()
    {
        Latched = _latchers.Count > 0;
        Restrained = _latchers.Exists(l => l?.Machine is ILatcher { RestrainsVictim: true });
        if (!Latched) Carried = false;
    }

    protected override void OnHit(Projectile projectile)
    {
        GUIBar.Update(); 
        if (Main.PlayerInfo == this)
        {
            ScreenShake.Shake(55f, 0.18f, 0.18f);
            ScreenDamageFlash.Show(0.42f, 0.28f);
        }
        Machine.SetState<MobHit>();

        if (projectile.SourceInfo?.Machine is IItemThief thief &&
            UnityEngine.Random.value < thief.DropChance)
            DropHeldItem();

        // Whatever hurt a party member is hostile from now on, whoever it hurt.
        if (projectile.SourceInfo is not MobInfo { Machine: not null } attacker) return;
        attacker.MarkHostile();

        // An AI player fights back, dropping whatever structure job it was on — the job stays
        // in WorkOrder so the ally resumes it once this fight ends. A human player's target
        // is mouse-driven.
        if (controllerId != -1) return;

        Target = attacker;
        ActionType = IActionType.Hit;
        PathingStatus = PathingStatus.Pending;
    }

    public bool IsLowHealth => Health * 4 <= HealthMax;

    /// <summary>Only a player with human input takes a target from landing a hit (that is
    /// how swinging at a tree starts mining it). An AI-controlled player's brain owns its
    /// target, so a swing that clips a tree while fighting must not turn into a mining job.</summary>
    public override void AcquireTarget(Info target)
    {
        if (controllerId == -1) return;
        if (target is MobInfo mob && mob is not PlayerInfo) mob.MarkHostile();
        // Hitting a structure is an order to work on it, kept after control moves on.
        if (target is StructureInfo { IsWorkJob: true } job)
        {
            WorkOrder = job;
            DeclinedWork = null;
            PlayerMachine.OrderIdleAllies(job);
        }
        base.AcquireTarget(target);
    }

    /// <summary>True while the player's current target is a structure it is working on.</summary>
    public bool IsWorking => Target is StructureInfo && ActionType is IActionType.Hit or IActionType.Dig;

    /// <summary>GUI status icon shown while the player has a mining/cutting task.</summary>
    public string GuiStatusIcon => IsWorking ? "GUI/StatusWorking" : null;

    /// <summary>Stop working and drop the current target.</summary>
    public bool CancelTask()
    {
        if (WorkOrder != null) DeclinedWork = WorkOrder;
        else if (Target is StructureInfo job) DeclinedWork = job;
        bool cancelled = ReleaseWork();
        if (Target == null) return cancelled;
        CancelTarget();
        return true;
    }

    /// <summary>Stop working: forget the remembered structure job and, when the player is
    /// currently on a structure, drop that target too. Returns true if a structure target
    /// was released — false when the player wasn't working on one.</summary>
    public bool ReleaseWork()
    {
        WorkOrder = null;
        if (!IsWorking) return false;
        CancelTarget();
        return true;
    }

    public ItemSlot HeldSlot =>
        ReferenceEquals(this, Main.PlayerInfo) ? Inventory.Held : Storage?.GetSelected();

    public bool DropHeldItem()
    {
        ItemSlot held = HeldSlot;
        if (held == null || held.isEmpty() || Storage == null) return false;

        Inventory.DropToWorld(held, held.Stack, Storage, position);
        return true;
    }

    protected override void OnUpdate()
    {
        base.OnUpdate();
        UpdateStatusVisuals();
        UpdateMovementHunger();
        switch (PlayerStatus)
        {
            case PlayerStatus.Respawn: // invulnerable until Iframes run out, still in control
                if (IframesCurrent > 1) break;
                Revive();
                break;

            case PlayerStatus.Incapacitated: // downed: no control, no movement
                Direction = Vector3.zero;
                SpeedTarget = 0f;
                SpeedCurrent = 0f;
                return;

            case PlayerStatus.Active:
                if (Health <= 0)
                {
                    if (Helper.IsHost()) Die();
                    return;
                }
                break;
        }

        UpdateStatusEffects();
        UpdateGuard();
        UpdateBackpack();
        UpdateHungerStage();
        UpdateBleedVisuals();

        FaceTarget = Equipment != null || Target != null;

        bool isSelected = Main.PlayerInfo == this;
        bool blockedByOther = PlayerSync.IsClaimedByRemoteClient(uid);
        bool claimedByOtherClient = !Helper.IsHost() && !PlayerSync.CanLocalClientControl(uid);
        bool canControl = isSelected && !blockedByOther && !claimedByOtherClient;

        if (canControl)
        {
            TargetScreenDir = (Input.mousePosition - new Vector3(Screen.width / 2f, Screen.height / 2f, 0)).normalized;
            AimPosition = Control.MouseTarget ?
                Control.MouseTarget.transform.position + Vector3.up * 0.55f :
                Control.MousePosition + Vector3.up * 0.15f;
        }

        if (IsRestrained)
        {
            Direction = Vector3.zero;
            SpeedTarget = 0f;
            Velocity = Carried ? Vector3.zero : new Vector3(0f, Velocity.y, 0f);
        }
        else if (canControl && (Target == null || !ActionType.IsPickUpOrInteract()))
        {
            if (!IsInRenderRange) return;
            SpeedTarget = (Control.Inst.Sprint.Key() ? SpeedAir : SpeedGround) * HungerScale;
            HandleMovement();
        }
        else if (!isSelected && !blockedByOther)
        {
            if (Target != null) AimPosition = Target.position;
            // AI-controlled party members move 1.5x faster 
            SpeedTarget = (IsGrounded ? SpeedGround : SpeedAir) * 1.7f;
        }
        SpeedTarget *= EffectiveSpeedModifier * UpgradeSpeedMultiplier * ColdSpeedMultiplier * WindSpeedMultiplier;
 
        
        //fall damage
        if (Velocity.y < 0f)
        {
            _fallSpeed = Mathf.Min(_fallSpeed, Velocity.y);
            if (Velocity.y < -10f) AirTime += Time.deltaTime;
        }
        else
        {
            if (AirTime > FallDamageTime)
            {
                int change = (int)(_fallSpeed * 6f / Gravity);
                if (change > 0)
                {
                    ApplyDamage(change);
                    Audio.PlaySFX(SfxID.HitPlayer, position);
                }
            }
            AirTime = 0f;
            _fallSpeed = 0f;
        }
    }

    private void Die()
    {
        ReleaseLatches();
        Audio.PlaySFX(DeathSfx, position);
        bool wasControlled = Main.PlayerInfo == this;

        SkeletonMachine.SpawnRemains(position, Storage);
        Backpack?.DropAll(position);

        PlayerSync.BroadcastPlayerUnload(this);
        EntityMachine?.Unload();
        Save.Inst.RemovePlayer(this);

        if (IsDelver) return;

        // Hand control to the next surviving party member. Covers both the normal
        // case (this was the controlled player) and a dangling Main.PlayerInfo that
        // still points at this removed player.
        bool humansAlive = Save.Inst.players.Exists(p => !p.IsDelver && !p.Destroyed && p.Machine != null);
        if (wasControlled || Main.PlayerInfo == this || Main.PlayerInfo?.Machine == null)
        {
            if (!humansAlive)
                Dive.Fail();
            else
                Control.SetNextPlayer();
        }

        GUIBar.Update();
        GUIMain.SyncHudVisibility();
    }

    // Revive: restore health/control and refresh the local HUD.
    private void Revive()
    {
        // A revived player starts clean: drop lingering debuffs (and their
        // max-health penalties) instead of waking up still on fire.
        ReleaseLatches();
        ClearPanic();
        Machine?.GetModule<StatusEffectModule>()?.RemoveAll();
        Hunger = HungerMax;
        Health = HealthMax;
        Stamina = StaminaCap;
        IsTired = false;
        Velocity = Vector2.zero;
        AirTime = 0f;
        _fallSpeed = 0f;
        PlayerStatus = PlayerStatus.Active;
        if (Main.PlayerInfo == this)
        {
            if (Equipment != null && SpriteTool != null) SpriteTool.gameObject.SetActive(true);
            GUIBar.Update();
        }
        Inventory.RefreshInventory();
        Machine.SetState<DefaultState>();
    }

    public override void ApplyDamage(int amount, bool crit = false)
    {
        int before = Health;
        base.ApplyDamage(amount, crit);
        if (Health < before)
        {
            ReleaseLatches();
            ClearPanic();
        }
    }

    protected override int AbsorbDamage(int damage)
    {
        if (!Helper.IsHost()) return damage;
        int remaining = Guard.Absorb(this, damage);
        if (damage > 0 && remaining == 0)
            FloatingText.ShowBlocked(position + Vector3.up * 0.9f);
        return remaining;
    }

    protected override bool TryEvade() =>
        Helper.IsHost() && UnityEngine.Random.value <
        Guard.Evade(Storage) + (controllerId == -1 ? 0.17f : 0f); // AI players have higher base evade

    private void UpdateGuard()
    {
        int previousMax = GuardMax;
        Guard.Refresh(this);
        if (GuardMax > previousMax)
        {
            FloatingText.ShowGuard(position + Vector3.up, GuardMax - previousMax);
            Machine?.GetModule<BarkModule>()?.OnArmorEquipped();
        }
        if (GuardMax != previousMax) GUIBar.Update();
        if (!Helper.IsHost()) return;
        if (GuardCurrent >= GuardMax)
        {
            _guardAccumulator = 0f;
            return;
        }
        if (Time.time < GuardRechargeAt)
        {
            _guardAccumulator = 0f;
            return;
        }

        _guardAccumulator += Helper.GetDeltaTime();
        if (_guardAccumulator < Guard.RechargeInterval) return;
        _guardAccumulator = 0f;
        GuardCurrent++;
        GUIBar.Update();
    }

    private void UpdateBackpack()
    {
        if (Backpack == null) return;
        int slots = Guard.BackpackSlots(Storage);
        if (Backpack.Capacity == slots) return;
        Backpack.Capacity = slots;
        Backpack.NotifyChanged();
    }

    private void UpdateStatusEffects()
    {
        if (!Helper.IsHost()) return;

        if (Time.time >= _staminaRegenBlockedUntil)
        {
            float hungerScale = HungerMax > 0
                ? Mathf.Lerp(StarvingStaminaRegenScale, 1f, (float)Hunger / HungerMax)
                : 1f;
            Stamina = Mathf.Min(StaminaCap, Stamina + (StaminaRegenPerSecond + StaminaRegenBonus) * hungerScale * Helper.GetDeltaTime());
        }

        if (IsTired)
        {
            if (Stamina >= TiredRecoverStamina) IsTired = false;
        }
        else if (Stamina <= 0f) IsTired = true;

        StatusEffectModule module = Machine.GetModule<StatusEffectModule>();
        SetEffect(module, WellFed, HungerMax > 0 && Hunger >= HungerMax * WellFedThreshold);
        SetEffect(module, Tired, IsTired);
    }

    private static void SetEffect(StatusEffectModule module, StatusEffect effect, bool active)
    {
        if (active) module.Apply(effect);
        else module.Remove(effect.EffectID);
    }

    public void SpendSwingStamina()
    {
        if (!Helper.IsHost()) return;
        bool exhausted = Stamina <= SwingStaminaCost;
        Stamina = Mathf.Max(0f, Stamina - SwingStaminaCost);
        _staminaRegenBlockedUntil = Time.time + SwingRegenDelay;
        if (Stamina <= 0f) IsTired = true;

        if (!exhausted || Main.PlayerInfo != this || Time.time < _sweatReadyTime) return;

        _sweatReadyTime = Time.time + SweatInterval;
        Particle.Create(Machine.transform.position + new Vector3(0f, 0.9f, 0f), Particles.Sweat, true);
        Entity.SpawnItem(ID.Sweat, Machine.transform.position, stackOnSpawn: false);
    }

    /// <summary>Drip blood while badly wounded or afflicted by the Bleeding effect,
    /// paced like the sweat beads an exhausted player sheds.</summary>
    private void UpdateBleedVisuals()
    {
        if (!Helper.IsHost()) return;
        bool bleeding = Machine.GetModule<StatusEffectModule>()?.Has(ID.Bleed) == true;
        if (!IsLowHealth && !bleeding) return;
        if (Time.time < _bleedReadyTime) return;

        _bleedReadyTime = Time.time + BleedInterval;
        Particle.Create(Machine.transform.position + new Vector3(0f, 0.9f, 0f), Particles.Bleed, true);
    }

    private void UpdateStatusVisuals()
    {
        bool active = PlayerStatus == PlayerStatus.Active;
        float ramp = Mathf.SmoothStep(0f, 1f, BlinkTiredness);

        float pulse = 0f;
        if (active && ramp > 0f)
        {
            _tiredBlinkPhase += Time.deltaTime * Mathf.Lerp(TiredBlinkRateFast, TiredBlinkRateSlow, ramp) * Mathf.PI * 2f;
            pulse = 0.5f - 0.5f * Mathf.Cos(_tiredBlinkPhase);
        }
        else _tiredBlinkPhase = 0f;
        SpriteCharRenderer.color = Color.Lerp(Color.white, Color.Lerp(TiredTint, ExhaustedTint, ramp), ramp * pulse * TiredBlinkStrength);

        string line = null;
        if (active)
        {
            line = IsLowHealth ? "I'm hurt!"
                : IsStoring ? StorageStatusLine()
                : IsWorking ? "Right, back to it."
                : null;
        }
        AnnounceStatus(line);
    }

    private void AnnounceStatus(string line)
    {
        if (line == _statusLine) return;
        _statusLine = line;
        if (line != null) Machine.GetModule<BarkModule>()?.Say(line);
    }

    private bool IsStoring => ActionType == IActionType.Store && Target != null;

    /// <summary>Bark shown while storing loot or handing it to another player.</summary>
    private string StorageStatusLine()
    {
        if (Target is PlayerInfo) return "Take this.";

        if (Target?.Container is { List: not null } storage)
        {
            int used = 0;
            foreach (ItemSlot slot in storage.List)
                if (slot is { Stack: > 0 }) used++;

            if (used >= 7) return "Storage's full!";
            if (used >= 4) return "Storage's getting full.";
        }
        return "Putting this away.";
    }

    private void UpdateHungerStage()
    {
        if (!Helper.IsHost()) return;

        if (CurrentHungerStage == HungerStage.V)
        {
            ApplyDamage(Health);
            return;
        }

        HealthMax = Mathf.Max(1, (int)(BaseHealthMax * HungerScale));
        if (Health > HealthMax) ApplyDamage(Health - HealthMax);
    }

    private void UpdateMovementHunger()
    {
        if (!Helper.IsHost()) { _moveHungerAccumulator = 0; return; }
        if (Direction == Vector3.zero) { _moveHungerAccumulator = 0; return; }
        _moveHungerAccumulator += Helper.GetDeltaTime();
        if (_moveHungerAccumulator < MoveHungerInterval) return;
        _moveHungerAccumulator = 0;
        if (Hunger > 0) Hunger--;
        GUIBar.Update();
    }

    private void HandleMovement()
    { 
        if (IsGrounded)
        {
            _coyoteTimer = CoyoteTime; // Reset coyote timer when grounded
        }
        else
        {
            _coyoteTimer -= Helper.GetDeltaTime(); // Decrease coyote timer when not grounded
        }

        if (Control.Inst.Jump.KeyDown())
        {
            if (Main.Fly)
                Velocity.y = JumpVelocity;
            else 
                _jumpGraceTimer = JumpGraceTime; // Reset jump grace timer when jump key is pressed
        }
        else
        {
            _jumpGraceTimer -= Helper.GetDeltaTime(); // Decrease jump grace timer
        }

        if ((IsGrounded || _coyoteTimer > 0) && _jumpGraceTimer > 0)
        {
            Velocity.y = JumpVelocity;
            _jumpGraceTimer = 0; // Reset jump grace timer after jumping
        }
        IsGrounded = Velocity.y == 0;
        
        
        
        if (PlayerMachine.IsRallyDriving(this)) return;
        Vector2 rawInput = Control.GetMovementAxis();
        if (rawInput == Vector2.zero)
        {
            Direction = Vector2.zero;
            return;
        }
        float orbitRotation = Mathf.Deg2Rad * -ViewPort.OrbitRotation;
        float cosAngle = Mathf.Cos(orbitRotation);
        float sinAngle = Mathf.Sin(orbitRotation);
        Direction.x = rawInput.x * cosAngle - rawInput.y * sinAngle;
        Direction.z = rawInput.x * sinAngle + rawInput.y * cosAngle; 
        Direction = Direction.normalized; 
        Direction = new Vector3(
            Direction.x > 0.001f ? 1f : Direction.x < -0.001f ? -1f : 0f,
            0f,
            Direction.z > 0.001f ? 1f : Direction.z < -0.001f ? -1f : 0f
        );
    }
}