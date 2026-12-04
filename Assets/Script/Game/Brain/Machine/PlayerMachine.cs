
using UnityEngine;
 
public class PlayerMachine : MobMachine, IActionSecondaryInteract
{
    protected new PlayerInfo Info => GetModule<PlayerInfo>();

    // Party leader the allies follow; null when there is nobody left to follow.
    private static PlayerInfo Leader => Main.PlayerInfo is PlayerInfo { Destroyed: false } leader ? leader : null;

    // Equip the tool Info.Target needs. False (with the target dropped) when the bag has no
    // such tool left — the human path stops the swing, an ally stops the job.
    private bool EnsureToolForTarget()
    {
        if (Info.Target is not StructureInfo target) return true;
        if (Info.Storage.SetTool(target.operationType)) return true;

        Info.CancelTarget();
        return false;
    }

    public static Info CreateInfo()
    { 
        PlayerInfo player = new PlayerInfo()
        {  
            HitboxType = HitboxType.Friendly,
            targetHitboxType = HitboxType.Passive,
            Storage = new Storage(9),
            HealthMax = 8,
            Mana = 100,
            Sanity = 100,
            Stamina = PlayerInfo.StaminaMax,
            SpeedLogic = 5,
            SpeedGround = 6,
            SpeedAir = 6,
            Iframes = 100, 
            PathAmount = 6000,
            MaxStuckCount = 8,
            AccelerationTime = 0.3f,
            DecelerationTime = 0.1f,
            DistAttack = 2,
            Gravity = -40f,
            JumpVelocity = 12f,
            DeathSfx = SfxID.DeathPlayer,
            HitSfx = SfxID.HitPlayer, 
            CharSprite = ID.Chito 
        };
        return player;
    }
    public override void OnStart()
    {    
        AddModule(new SpriteOrbitModule(transform)); 
        AddModule(new GroundAnimationModule()); 
        AddModule(new GroundMovementModule()); 
        AddModule(new GroundPathingModule()); 
        
        AddState(new IncapacitatedState());
        AddState(new MobAttackSwing());
        AddState(new MobAttackThrust());
        AddState(new MobAttackShoot());
        AddState(new MobAttackThrow());
        AddState(new MobConsume());
        AddState(new MobChaseAction());
        AddState(new MobHit());
        AddState(new MobEscape());
        AddState(new EquipSelectState());   
        AddState(new MobCraftState());

        // Allies need this on start-up; the controlled player gets it via Inventory.RefreshInventory.
        Inventory.RefreshHeldItem(Info);
    }

    public void OnActionSecondary(Info info)
    {
        // A bag is UI, not a state of its owner: opening it here would stall the ally's
        // brain (which only runs in Default/MobChaseAction) for as long as it is looked at.
        ContainerWindow.Toggle(Info);
    }
    
    /// <summary>True while a snare flea is latched on (its Bugged slow is active).</summary>
    private bool IsBugged() => GetModule<StatusEffectModule>()?.Has(ID.SnareFlea) ?? false;
    
    private void HandleInput()
    {
        if (transform.position.y < -50)
        {
            MapCull.ForceRevertMesh(); 
            transform.position = new Vector3(Main.Player.transform.position.x , World.Inst.Bounds.y + 40, Main.Player.transform.position.z);
        }
         
        if (Info.Target != null && Info.ActionType.IsPickUpOrInteract() && AnyMoveKeyDown())
        {
            Info.CancelTarget();
        }
    }

    // Moving cancels a pending pickup/interaction. Uses the bound Control keys instead of
    // hard-coded KeyCodes so rebinds keep working.
    private static bool AnyMoveKeyDown()
    {
        Control control = Control.Inst;
        return control.Up.KeyDown() || control.Down.KeyDown() || control.Left.KeyDown() ||
               control.Right.KeyDown() || control.Jump.KeyDown();
    }
    
    public override void OnUpdate()
    {
        Info.position = transform.position;

        if (PlayerSync.IsClaimedByRemoteClient(Info.uid)) return;
        if (Main.PlayerInfo == Info)
        {
            HandleInput();
            if (!IsCurrentState<DefaultState>()) return;

            if (Info.Target != null && Info.ActionType.IsPickUpOrInteract())
            {
                SetState<MobChaseAction>();
                return;
            }

            if (GUIStorage.HoveringSlot || GUIMain.Map is { IsOpen: true }) return;
            if (Info.CanAttack && Control.Inst.ActionPrimary.Key() && !IsBugged())
                Attack();
            else if (Info.Equipment?.Info.Type == ItemType.Consumable && Control.Inst.ActionPrimary.KeyDown())
                SetState<MobConsume>();
            return;
        }

        UpdateAllyBrain();
    }
     
    // ---- Ally AI (Death Road to Canada style) ----

    /// <summary>Recall all allies: cancel their current target/action (and any remembered
    /// structure job), so the brain falls back to following the leader. Runs on the host
    /// (authority over ally AI).</summary>
    public static void RecallAllies()
    {
        if (Save.Inst?.players == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == Main.PlayerInfo || player.Destroyed) continue;
            if (player.Machine is not PlayerMachine ally) continue;
            ally.Info.ReleaseWork();
            ally.Info.CancelTarget();
        }
    }

    public static void OrderIdleAllies(StructureInfo job)
    {
        if (job.Destroyed || Save.Inst?.players == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == Main.PlayerInfo || player.Destroyed || player.controllerId != -1) continue;
            if (player.Machine is not PlayerMachine ally || player.Target != null) continue;
            if (!player.Storage.SetTool(job.operationType)) continue;
            ally.Info.WorkOrder = job;
            ally.Info.Target = job;
            ally.Info.ActionType = IActionType.Hit;
            ally.SetState<MobChaseAction>();
        }
    }

    // Drives non-controlled party members. Priority order:
    //   1. finish a fight already under way (an ally only starts one when idle),
    //   2. finish the structure job this ally was ordered to do, unless a threat closes on
    //      the ally — then it drops the job (kept in WorkOrder) and fights,
    //   3. roaming/targetless: pick a new fight or sweep up loot,
    //   4. otherwise trail the leader.
    // Allies never adopt the leader's target — the only way they get a structure job is by
    // the player controlling them and hitting it, which leaves the target on the ally when
    // control moves on. SetState is a no-op when already in MobChaseAction, so calling it
    // unconditionally just retargets via Info.Target while following. Protected so
    // DelverMachine can drive itself with the same brain.
    protected void UpdateAllyBrain()
    {
        if (Info.PlayerStatus == PlayerStatus.Incapacitated) return;
        if (!IsCurrentState<DefaultState>() && !IsCurrentState<MobChaseAction>()) return;

        if (Info.ActionType.IsPickUpOrInteract())
        {
            bool keep = Info.Target != null &&
                        (Info.ActionType == IActionType.Interact || CanSweepLoot());
            if (keep) return;
            Info.CancelTarget();
            Info.ActionType = IActionType.Follow;
        }

        // Harvestables (grass, flowers, mud piles, fallen logs) are pickup-scale decor;
        // an ally shouldn't stay locked onto one instead of following the leader.
        if (Info.Target is HarvestableInfo)
            Info.CancelTarget();

        if (EngagedEnemy is { } enemy)
        {
            if (IsBeyondPartyRange(transform.position) || IsBeyondPartyRange(enemy.position))
            {
                Info.CancelTarget();
                FollowLeader();
                return;
            }

            if (Info.IsTired)
            {
                if (Info.Storage.SetRangedWeapon())
                {
                    Info.ActionType = IActionType.Hit;
                    SetState<MobChaseAction>();
                }
                else SetState<MobEscape>();
                return;
            }

            if (TryEngageEnemy(enemy) || TryContinueWork()) SetState<MobChaseAction>();
            return;
        }

        if (Info.WorkOrder != null && !IsBeyondPartyRange(transform.position) &&
            FindNearbyThreat() is { } assailant && TryDefendSelf(assailant))
        {
            SetState<MobChaseAction>();
            return;
        }

        if (TryContinueWork() || (!Info.IsTired && (TryEngageEnemy() || TryAcquireLootTarget())) ||
            TryStoreLootInContainer() || TryHandOffSurplus())
        {
            SetState<MobChaseAction>();
            return;
        }

        FollowLeader();
    }

    private void FollowLeader()
    {
        if (!IsCurrentState<DefaultState>()) return;
        if (Leader is not PlayerInfo leader) return;
        Info.Target = leader;
        Info.ActionType = IActionType.Follow;
        SetState<MobChaseAction>();
    }

    /// <summary>The enemy this ally is already trading blows with (its target, when that
    /// target is a threat), or null.</summary>
    private MobInfo EngagedEnemy
    {
        get
        {
            MobInfo enemy = Info.Target as MobInfo;
            return enemy != null && !enemy.Destroyed && IsThreat(enemy) ? enemy : null;
        }
    }

    // Keeps the ally fighting. It stays on the enemy it already engaged (passed in) until the
    // party moves out of range, and otherwise engages the nearest threat around the leader.
    // Either way it needs something it can actually swing.
    private bool TryEngageEnemy(MobInfo engaged = null)
    {
        MobInfo enemy = engaged;
        if (enemy == null)
        {
            if (Leader is not PlayerInfo leader || IsBeyondPartyRange(transform.position)) return false;

            enemy = FindNearestThreat();
            if (enemy == null || IsBeyondPartyRange(enemy.position) ||
                Vector3.Distance(leader.position, enemy.position) > Info.DistAlert) return false;
        }

        if (!TryDefendSelf(enemy))
        {
            if (engaged != null) Info.CancelTarget();
            return false;
        }
        return true;
    }

    private bool TryDefendSelf(MobInfo threat)
    {
        if (!Info.Storage.SetWeapon()) return false;
        Info.Target = threat;
        Info.ActionType = IActionType.Hit;
        return true;
    }

    private const float PartyRange = 12f;

    private bool IsBeyondPartyRange(Vector3 point) =>
        Leader is PlayerInfo leader && Vector3.Distance(leader.position, point) > PartyRange;

    private bool TryContinueWork()
    {
        if (Info.WorkOrder is not { Destroyed: false } job)
        {
            Info.WorkOrder = null;
            return false;
        }

        if (IsBeyondPartyRange(job.position))
        {
            if (Info.IsWorking) Info.CancelTarget();
            return false;
        }

        Info.Target = job;
        if (!EnsureToolForTarget())
        {
            Info.WorkOrder = null;
            return false;
        }

        Info.ActionType = IActionType.Hit;
        return true;
    }

    // A threat is anything the party must defend against: an enemy, a mob that has already
    // damaged a player (tree mimics and enraged visitors are hostile despite a passive
    // hitbox), or a passive animal that is fighting back. Docile animals use their target as
    // a flee anchor, so PassiveInfo's default ActionType can't be used as the signal.
    private bool IsThreat(MobInfo mob)
    {
        if (mob == null || mob.Destroyed) return false;
        if (mob.HitboxType == HitboxType.Enemy || mob.HostileToPlayers) return true;
        return mob is SheepInfo sheep && sheep.Retaliating;
    }

    // Nearest threat in the ally's alert radius.
    private MobInfo FindNearestThreat()
    {
        return EntityScan.FindNearest(transform.position, Info.DistAlert, i => i is MobInfo m && IsThreat(m)) as MobInfo;
    }

    private MobInfo FindNearbyThreat()
    {
        MobInfo threat = FindNearestThreat();
        return threat != null && !IsBeyondPartyRange(threat.position) ? threat : null;
    }

    private bool CanFight => Info.Storage.HasWeapon();

    private bool InCombat =>
        CanFight && (FindNearbyThreat() != null || Leader is { Target: MobInfo mob } && IsThreat(mob));

    private bool CanSweepLoot() => !IsBeyondPartyRange(transform.position) && !InCombat;

    // ---- Loot pickup ----

    private const float LootRadius = 3f;

    private const float LootReachPerTier = 2f;

    private bool TryAcquireLootTarget()
    {
        if (Info.CantLoot || !CanSweepLoot()) return false;

        ItemInfo best = null;
        float bestScore = float.MinValue;

        EntityScan.ForEach(transform.position, MaxLootRadius(), IsWantedLoot, info =>
        {
            ItemInfo item = (ItemInfo)info;
            if (IsBeyondPartyRange(item.position)) return;

            int worth = Trade.Worth(item.item.ID) * item.item.Stack;
            float distance = Vector3.Distance(transform.position, item.position);
            if (distance > LootRadius + (int)Trade.TierOf(worth) * LootReachPerTier) return;

            float score = worth - distance;
            if (score <= bestScore) return;
            bestScore = score;
            best = item;
        });

        if (best == null) return false;

        Info.Target = best;
        Info.ActionType = IActionType.PickUp;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private static float MaxLootRadius() =>
        LootRadius + (int)WorthTier.Legendary * LootReachPerTier;

    private const float ShelfRange = 6f;

    private const float CarriageRange = 8f;

    private const float ShelfScanInterval = 0.5f;

    private float _nextShelfScan;

    private bool TryStoreLootInContainer()
    {
        if (!Helper.IsHost()) return false;
        if (!CanSweepLoot()) return false;
        if (Time.time < _nextShelfScan) return false;
        _nextShelfScan = Time.time + ShelfScanInterval;

        bool carryingLoot = Info.Storage.List.Exists(IsStorableCarried);
        bool carryingCoins = Info.Storage.List.Exists(IsCarriedCoin);
        if (!carryingLoot && !carryingCoins) return false;

        // The party wagon takes everything, loot and coin alike; without one, money is
        // stashed in a lockbox and loose loot goes on a shelf.
        var deposit = FindDepositTarget(ID.Carriage, CanDepositAnythingTo, CarriageRange);
        deposit ??= carryingCoins ? FindDepositTarget(ID.Lockbox, CanDepositCoinsTo, ShelfRange) : null;
        if (deposit == null && carryingLoot) deposit = FindDepositTarget(ID.Shelf, CanDepositTo, ShelfRange);
        if (deposit == null) return false;

        Info.Target = deposit;
        Info.ActionType = IActionType.Store;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private Info FindDepositTarget(ID id, System.Func<Storage, bool> canDeposit, float range)
    {
        return EntityScan.FindNearest(transform.position, range,
            i => i.id == id && !i.Destroyed && InStoreReach(i.position) &&
                 i.Container is Storage storage && canDeposit(storage));
    }

    /// <summary>Whether a container sits inside the party bubble, so hauling to it never
    /// pulls the ally out of range and back — that made them pace back and forth.</summary>
    private bool InStoreReach(Vector3 point) =>
        Leader is PlayerInfo leader && Vector3.Distance(leader.position, point) <= PartyRange - 2f;

    private bool CanDepositAnythingTo(Storage wagon) =>
        Info.Storage.List.Exists(slot =>
            (IsStorableCarried(slot) || IsCarriedCoin(slot)) && wagon.CanFit(slot));

    private bool CanDepositTo(Storage shelf) =>
        Info.Storage.List.Exists(slot => IsStorableCarried(slot) && shelf.CanFit(slot));

    private bool CanDepositCoinsTo(Storage lockbox) =>
        Info.Storage.List.Exists(slot => IsCarriedCoin(slot) && lockbox.CanFit(slot));

    private static bool IsCarriedCoin(ItemSlot slot) =>
        slot is { Stack: > 0, Info: not null } && Trade.IsCoin(slot.ID);

    private bool IsStorableCarried(ItemSlot slot) =>
        HasStorableLoot(slot) && !ReferenceEquals(slot, Info.Equipment);

    public void StoreLoot(Storage shelf)
    {
        if (shelf == null) return;

        bool lockbox = shelf.info is ContainerInfo { id: ID.Lockbox };
        bool wagon = shelf.info is CarriageInfo;
        bool moved = false;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            bool storable = lockbox ? IsCarriedCoin(slot)
                : wagon ? IsStorableCarried(slot) || IsCarriedCoin(slot)
                : IsStorableCarried(slot);
            if (!storable) continue;
            if (shelf.TryStore(slot)) moved = true;
        }
        if (!moved) return;

        Info.Storage.NotifyChanged();
        // A little dust puff where the items land, so the deposit reads visually.
        if (Helper.IsHost())
        {
            Vector3 at = shelf.info != null ? shelf.info.position : transform.position;
            Particle.Create(at + new Vector3(0f, 0.6f, 0f), Particles.Dust, false);
        }
    }

    private static bool HasStorableLoot(ItemSlot slot) =>
        slot is { Stack: > 0 } && slot.Info != null && !Trade.IsCoin(slot.ID) &&
        slot.Info.Type is ItemType.Material or ItemType.Block;

    private const float OrganizeInterval = 1f;

    private float _nextOrganize;

    /// <summary>Merge split stacks across the party: walk to a member and hand them a
    /// stackable stack so the same item ends up in one place, or free a slot when full.</summary>
    private bool TryHandOffSurplus()
    {
        if (!Helper.IsHost() || !CanSweepLoot()) return false;

        // Already hauling a stack to somebody: keep walking until the Store action fires.
        if (Info.ActionType == IActionType.Store && Info.Target is PlayerInfo { Destroyed: false })
            return true;

        if (Time.time < _nextOrganize) return false;
        _nextOrganize = Time.time + OrganizeInterval;

        bool full = !Info.Storage.List.Exists(slot => slot.isEmpty());
        ItemSlot gift = null;
        PlayerInfo recipient = null;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            if (!IsGiftable(slot)) continue;
            PlayerInfo candidate = FindGiftRecipient(slot, full);
            if (candidate == null) continue;
            if (gift != null && slot.Stack >= gift.Stack) continue;
            gift = slot;
            recipient = candidate;
        }
        if (gift == null) return false;

        Info.Target = recipient;
        Info.ActionType = IActionType.Store;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private bool IsGiftable(ItemSlot slot) =>
        slot is { Stack: > 0, Info: not null } && !slot.Locked &&
        !ReferenceEquals(slot, Info.Equipment) && !Trade.IsCoin(slot.ID) &&
        slot.Info.Type is ItemType.Material or ItemType.Block or ItemType.Consumable;

    private PlayerInfo FindGiftRecipient(ItemSlot gift, bool allowNewStack)
    {
        if (Save.Inst?.players == null) return null;

        PlayerInfo recipient = null;
        float bestScore = float.MaxValue;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player == Info || player.Destroyed) continue;
            if (player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (player.Storage == null || !player.Storage.CanFit(gift)) continue;

            bool merges = player.Storage.Count(gift.ID) > 0;
            // A stack only moves to a new owner to free a slot, and only into a bag with
            // room to spare — two full bags would otherwise keep handing it back and forth.
            if (!merges && (!allowNewStack || EmptySlots(player.Storage) < 2)) continue;

            float score = (merges ? 0f : 1000f) + Vector3.Distance(transform.position, player.position);
            if (score >= bestScore) continue;
            bestScore = score;
            recipient = player;
        }
        return recipient;
    }

    private static int EmptySlots(Storage storage)
    {
        int empty = 0;
        foreach (ItemSlot slot in storage.List)
            if (slot.isEmpty()) empty++;
        return empty;
    }

    private void Give(PlayerInfo recipient, ItemSlot gift)
    {
        ItemSlot moved = new ItemSlot(gift.ID, gift.Stack)
        {
            Modifier = gift.Modifier,
            Durability = gift.Durability
        };
        gift.clear();
        recipient.Storage.AddItem(moved);
        Info.Storage.NotifyChanged();
    }

    /// <summary>Hand a stack over once the walk to the recipient is done, preferring an
    /// item that recipient already carries so the stacks merge.</summary>
    public void HandOver(PlayerInfo recipient)
    {
        if (recipient?.Storage == null) return;

        ItemSlot gift = null;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            if (!IsGiftable(slot) || !recipient.Storage.CanFit(slot)) continue;
            if (recipient.Storage.Count(slot.ID) > 0)
            {
                gift = slot;
                break;
            }
            gift ??= slot;
        }
        if (gift != null) Give(recipient, gift);
    }

    private bool IsWantedLoot(Info info)
    {
        if (info is not ItemInfo item || item.Destroyed) return false;
        if (!item.CanPickUp) return false;
        if (item.item.Info.HealOnPickup && Info.Health >= Info.HealthMax) return false;
        if (!Info.Storage.CanFit(item.item) && SlotToDropFor(item.item) == null) return false;
        return !IsLootClaimed(item);
    }

    private bool CarriesTool() =>
        Info.Storage.List.Exists(slot => slot is { Stack: > 0 } && slot.Info?.Type == ItemType.Tool);

    public void MakeRoomForPickup(ItemInfo item)
    {
        if (item == null || Main.PlayerInfo == Info) return;
        ItemSlot drop = SlotToDropFor(item.item);
        if (drop == null) return;
        Inventory.DropToWorld(drop, drop.Stack, Info.Storage, transform.position);
    }

    private ItemSlot SlotToDropFor(ItemSlot incoming)
    {
        if (incoming == null || incoming.isEmpty() || incoming.Info == null) return null;
        if (Info.Storage.CanFit(incoming)) return null;

        bool wantTool = incoming.Info.Type == ItemType.Tool;
        int incomingValue = Trade.Worth(incoming.ID) * incoming.Stack;
        bool hasTool = CarriesTool();
        bool toolUpgrade = !hasTool || incomingValue > BestToolValue();

        ItemSlot drop = null;
        int dropValue = int.MaxValue;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            if (slot is not { Stack: > 0 } || slot.Locked) continue;

            bool isTool = slot.Info?.Type == ItemType.Tool;
            int value = Trade.Worth(slot.ID) * slot.Stack;
            bool expendable = wantTool
                ? isTool ? value < incomingValue : toolUpgrade && (!hasTool || value < incomingValue)
                : !isTool && value < incomingValue;
            if (!expendable) continue;

            if (value >= dropValue) continue;
            dropValue = value;
            drop = slot;
        }
        return drop;
    }

    private int BestToolValue()
    {
        int best = 0;
        foreach (ItemSlot slot in Info.Storage.List)
            if (slot is { Stack: > 0 } && slot.Info?.Type == ItemType.Tool)
                best = Mathf.Max(best, Trade.Worth(slot.ID) * slot.Stack);
        return best;
    }

    private static bool IsLootClaimed(ItemInfo item)
    {
        if (Save.Inst?.players == null) return false;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed || player.Machine == null) continue;
            if (player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (player.Target == item && player.ActionType.IsPickUpOrInteract()) return true;
        }
        return false;
    }

    public override void Attack()
    {
        if (Main.PlayerInfo != Info && !PlayerSync.IsClaimedByRemoteClient(Info.uid))
        {
            if (!EnsureToolForTarget()) return;
        }

        if (Info.Equipment == null)
        {
            Info.Target = null;
            return;
        }

        ItemSlot equipped = Info.Equipment;
        bool thrown = equipped.Info.Gesture == ItemGesture.Shoot;

        base.Attack();

        if (equipped.Durability == -1) return;

        equipped.Durability--;
        if (equipped.Durability <= 0)
        {
            equipped.clear();
            Info.SetEquipment(null);
            if (thrown) GetModule<BarkModule>()?.OnWeaponBroke();
        }
        Info.Storage.NotifyChanged();
    }
    public void OnDrawGizmos()
    {
        if (Camera.current != Camera.main)
            return;

        GetModule<GroundPathingModule>().DrawGizmos();
    }
} 
