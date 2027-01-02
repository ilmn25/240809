using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMachine : MobMachine, IActionSecondaryInteract
{
    private const float PlaceSwingTelegraphSpeed = 0.7f;
    private const float PlaceSwingCooldownSpeed = 3f;
    private const float DarkSight = 2.5f;
    private const float MinGlow = 0.1f;
    private const float BlindBarkInterval = 25f;
    private const float DimSightFactor = 0.5f;
    public const float DimSpread = 8f;
    public const float DimMissChance = 0.25f;

    private static readonly string[] BlindLines =
    {
        "It's too dark! I can't see a thing!",
        "Can't see! Where is everyone?",
        "I need a light!",
        "Is that you? I can't see!",
    };

    private float _blindBarkAt;
    private int _blindFrame = -1;
    private bool _blind;
    private bool _dim;
    private float _offPadTime;
    private Coroutine _placeSwing;

    protected new PlayerInfo Info => GetModule<PlayerInfo>();

    private static PlayerInfo Leader => Main.PlayerInfo is PlayerInfo { Destroyed: false } leader ? leader : null;

    private void RefreshDarkness()
    {
        if (_blindFrame == Time.frameCount) return;
        _blindFrame = Time.frameCount;
        _blind = false;
        _dim = false;
        if (Save.Inst == null || !Environment.IsNight(Save.Inst.weather)) return;
        if (InLight) return;
        _blind = Environment.IsPitchBlack(Save.Inst.weather);
        _dim = Save.Inst.weather == EnvironmentType.Night;
    }

    private bool IsBlind
    {
        get
        {
            RefreshDarkness();
            return _blind;
        }
    }

    public bool InDimDarkness
    {
        get
        {
            RefreshDarkness();
            return _dim;
        }
    }

    private bool InLight
    {
        get
        {
            if (Torch.IsLit(Info.Equipment)) return true;
            if (PointLights.TryBrightestAt(transform.position, out Color glow) &&
                PointLights.Brightness(glow) > MinGlow) return true;
            return Leader is { } leader && Torch.IsLit(leader.Equipment) &&
                   Vector3.Distance(transform.position, leader.position) <= Torch.LightRange;
        }
    }

    private float Sight => IsBlind ? DarkSight : Info.DistAlert * (InDimDarkness ? DimSightFactor : 1f);

    private bool EnsureToolForTarget()
    {
        if (Info.Target is not StructureInfo target) return true;
        if (EquipToolFor(target)) return true;

        Info.CancelTarget();
        return false;
    }

    private bool EquipToolFor(StructureInfo job)
    {
        if (job is HarvestableInfo harvestable)
        {
            HarvestableDefinition definition = HarvestableRegistry.Get(harvestable.id);
            return definition != null && definition.RequiredTool != OperationType.None &&
                   Info.Storage.SetTool(definition.RequiredTool);
        }
        if (job.operationType == OperationType.None || !HasToolFor(Info.Storage, job.operationType, job.threshold))
            return false;
        return Info.Storage.SetTool(job.operationType);
    }

    public static Info CreateInfo()
    {
        PlayerInfo player = new PlayerInfo()
        {
            HitboxType = HitboxType.Friendly,
            targetHitboxType = HitboxType.Passive,
            Storage = new Storage(9),
            Backpack = new Storage(18) { Limited = true },
            HealthMax = 16,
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
        AddState(new MobPanic());
        AddState(new EquipSelectState());
        AddState(new MobCraftState());

        Inventory.RefreshHeldItem(Info);
    }

    public void OnActionSecondary(Info info)
    {
        ContainerWindow.Toggle(Info);
    }

    public bool PlaceSwinging => _placeSwing != null;
    public bool SuppressEquipSelect { get; set; }

    public bool CanPlace => IsCurrentState<DefaultState>() || IsCurrentState<EquipSelectState>();

    public void PlayPlaceSwing()
    {
        if (PlaceSwinging || !CanPlace || Info.Animator == null) return;
        _placeSwing = StartCoroutine(PlaceSwingRoutine());
    }

    private IEnumerator PlaceSwingRoutine()
    {
        Animator animator = Info.Animator;
        animator.speed = PlaceSwingTelegraphSpeed;
        yield return PlayEquipClip(animator, MobAnim.SwingTelegraphClip);
        if (!IsCurrentState<DefaultState>())
        {
            RestoreSwingSpeed(animator);
            _placeSwing = null;
            yield break;
        }
        animator.speed = 1f;
        yield return PlayEquipClip(animator, MobAnim.SwingClip);
        if (!IsCurrentState<DefaultState>())
        {
            RestoreSwingSpeed(animator);
            _placeSwing = null;
            yield break;
        }
        animator.speed = PlaceSwingCooldownSpeed;
        yield return PlayEquipClip(animator, MobAnim.SwingCooldownClip);
        _placeSwing = null;
        if (!IsCurrentState<DefaultState>())
        {
            RestoreSwingSpeed(animator);
            yield break;
        }
        MobAnim.Idle(animator);
    }

    private static void RestoreSwingSpeed(Animator animator)
    {
        if (animator.speed == PlaceSwingTelegraphSpeed || animator.speed == PlaceSwingCooldownSpeed)
            animator.speed = 1f;
    }

    private static IEnumerator PlayEquipClip(Animator animator, string clip) =>
        MobAnim.Wait(animator, clip, cancelIfInterrupted: true);

    private void HandleInput()
    {
        if (Info.Target != null && Info.ActionType.IsPickUpOrInteract() && AnyMoveKeyDown())
        {
            Info.CancelTarget();
        }
    }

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
            if (EnforceBoarding()) return;
            HandleInput();
            if (!IsCurrentState<DefaultState>()) return;

            if (Info.IsRestrained)
            {
                if (Info.CanAttack && Control.Inst.ActionPrimary.Key() && !GUIMain.PointerOverInteractiveUI() &&
                    !Control.PrimaryOnUi)
                    Attack();
                return;
            }

            if (Info.Target != null && Info.ActionType.IsPickUpOrInteract())
            {
                SetState<MobChaseAction>();
                return;
            }

            if (GUIMain.IsHover || GUIStorage.HoveringSlot) return;
            if (ConstructionPalette.Placing || Terraform.ClickConsumed || Control.PrimaryOnUi) return;
            if (Info.CanAttack && Control.Inst.ActionPrimary.Key() && !GUIMain.PointerOverInteractiveUI())
                Attack();
            else if (Info.Equipment?.Info.Type == ItemType.Consumable &&
                     Control.Inst.ActionPrimary.KeyDown() && !GUIMain.PointerOverInteractiveUI())
                SetState<MobConsume>();
            return;
        }

        UpdateAllyBrain();
    }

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

    private static Info _rally;
    private static bool _playerBoarded;
    private const float RallyRange = 15f;
    private const float RallyFightMargin = 1f;
    private const float OffPadLeeway = 0.75f;

    public static void RallyParty(Info rally)
    {
        _rally = rally;
        _playerBoarded = false;
    }

    public static void ClearRally()
    {
        Info target = _rally;
        _rally = null;
        _playerBoarded = false;
        if (target == null || Save.Inst?.players == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed || player.Target != target) continue;
            if (player.Machine != null) player.CancelTarget();
            else player.Target = null;
        }
    }

    /// <summary>Once the diver has stood on the pad while boarding, stepping off it hands
    /// control to the rally until they are back on: forced up, no input — after a short
    /// grace period so brushing the edge doesn't snatch the controls.</summary>
    private bool EnforceBoarding()
    {
        if (_rally == null || _rally.Destroyed || _rally.Machine == null) return false;
        if (Ship.OnPlatform(transform.position))
        {
            _playerBoarded = true;
            _offPadTime = 0f;
            if (Info.Target == _rally) Info.CancelTarget();
            return false;
        }
        if (!_playerBoarded) return false;
        if (Info.Target != _rally)
        {
            _offPadTime += Time.deltaTime;
            if (_offPadTime < OffPadLeeway) return false;
        }
        if (Info.Target != _rally || Info.ActionType != IActionType.Follow)
        {
            Info.ReleaseWork();
            Info.DeclinedWork = null;
            Info.Target = _rally;
            Info.ActionType = IActionType.Follow;
            SetState<MobChaseAction>();
        }
        return true;
    }

    public static bool IsRallyDriving(PlayerInfo player) => _rally != null && player != null && player.Target == _rally;

    private bool InRallyZone(Vector3 point) =>
        _rally != null && Vector3.Distance(_rally.position, point) <= Ship.Side * 0.5f + RallyFightMargin;

    /// <summary>AI allies rally from anywhere within <see cref="RallyRange"/> of the bell; the
    /// controlled diver keeps their own controls and is only held on the pad.</summary>
    private bool TryRally()
    {
        if (_rally == null) return false;
        if (_rally.Destroyed || _rally.Machine == null)
        {
            _rally = null;
            return false;
        }
        if (Info.Target != _rally && Vector3.Distance(transform.position, _rally.position) > RallyRange) return false;
        if (Info.Target == _rally && Info.ActionType == IActionType.Follow) return true;
        Info.ReleaseWork();
        Info.DeclinedWork = null;
        Info.Target = _rally;
        Info.ActionType = IActionType.Follow;
        SetState<MobChaseAction>();
        return true;
    }

    private static bool IsResourceJob(StructureInfo job) =>
        !job.PlayerBuilt && job is not (FurnitureInfo or CraftInfo or ContainerInfo);

    public static void OrderIdleAllies(StructureInfo job)
    {
        if (job.Destroyed || !IsResourceJob(job) || !job.IsWorkJob || Save.Inst?.players == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == Main.PlayerInfo || player.Destroyed || player.controllerId != -1) continue;
            if (player.Machine is not PlayerMachine ally || !ally.AcceptsOrder || ally.IsBlind) continue;
            if (!ally.EquipToolFor(job))
            {
                if (!ally.TryFetchFromRack(slot => WorkToolScore(slot, job.operationType))) continue;
                ally.Info.WorkOrder = job;
                ally.SetState<MobChaseAction>();
                continue;
            }
            ally.Info.WorkOrder = job;
            ally.Info.DeclinedWork = null;
            ally.Info.Target = job;
            ally.Info.ActionType = IActionType.Hit;
            ally.SetState<MobChaseAction>();
        }
    }

    private bool AcceptsOrder =>
        Info.WorkOrder is not { Destroyed: false } && !Info.IsWorking && !Info.ActionType.IsPickUpOrInteract() &&
        (Info.Target == null || Info.ActionType == IActionType.Follow);

    protected void UpdateAllyBrain()
    {
        if (Info.PlayerStatus == PlayerStatus.Incapacitated || Info.IsRestrained) return;
        if (Info.IsPanicked)
        {
            if (!IsCurrentState<MobPanic>() && !IsCurrentState<MobHit>()) SetState<MobPanic>();
            return;
        }
        if (!IsCurrentState<DefaultState>() && !IsCurrentState<MobChaseAction>()) return;

        if (EngagedEnemy is { } engaged)
        {
            Fight(engaged);
            return;
        }

        if (TryRally())
        {
            if (!Info.IsTired && TryRallyFight()) SetState<MobChaseAction>();
            return;
        }

        if (TryKeepAction())
        {
            SetState<MobChaseAction>();
            return;
        }

        if (IsBlind)
        {
            BarkBlind();
            if (TryEngageEnemy() || TryContinueWork() || FollowLeader()) SetState<MobChaseAction>();
            return;
        }

        bool acted =
            TryDefendWork() || TryShareTool() || TryAssistLeaderWork() || TryContinueWork() ||
            (!Info.IsTired && TryEngageEnemy()) || TryTidyToolRack() || TryAcquireLootTarget() ||
            TryStoreLootInContainer() || TryHandOffSurplus() || TryGatherNearby() || FollowLeader();

        if (acted) SetState<MobChaseAction>();
    }

    private void BarkBlind()
    {
        if (Time.time < _blindBarkAt) return;
        _blindBarkAt = Time.time + BlindBarkInterval;
        GetModule<BarkModule>()?.Say(BlindLines[Random.Range(0, BlindLines.Length)]);
    }

    private bool TryKeepAction()
    {
        if (IsBlind && Info.Target is { } blindTarget && blindTarget is not PlayerInfo &&
            Vector3.Distance(transform.position, blindTarget.position) > DarkSight)
        {
            Info.CancelTarget();
            Info.ActionType = IActionType.Follow;
            return false;
        }

        if (Info.ActionType.IsPickUpOrInteract())
        {
            bool keep = Info.Target != null &&
                        (Info.ActionType == IActionType.Interact || CanSweepLoot());
            if (keep) return true;
            Info.CancelTarget();
            Info.ActionType = IActionType.Follow;
        }

        if (Info.Target is HarvestableInfo harvestable && !ReferenceEquals(harvestable, Info.WorkOrder))
            Info.CancelTarget();

        return false;
    }

    private void Fight(MobInfo enemy)
    {
        if (_rally != null && !InRallyZone(enemy.position))
        {
            Info.CancelTarget();
            return;
        }

        if (IsBlind && Vector3.Distance(transform.position, enemy.position) > DarkSight)
        {
            Info.CancelTarget();
            Info.ActionType = IActionType.Follow;
            return;
        }

        if (IsBeyondPartyRange(transform.position) || IsBeyondPartyRange(enemy.position))
        {
            Info.CancelTarget();
            if (FollowLeader()) SetState<MobChaseAction>();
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
    }

    /// <summary>While rallying the party still fights, but only threats around the pad —
    /// nothing drags them off it.</summary>
    private bool TryRallyFight()
    {
        MobInfo threat = FindNearestThreat();
        return threat != null && InRallyZone(threat.position) && TryDefendSelf(threat);
    }

    private bool TryDefendWork()
    {
        if (Info.WorkOrder == null || IsBeyondPartyRange(transform.position)) return false;
        return FindNearbyThreat() is { } assailant && TryDefendSelf(assailant);
    }

    private const float GatherRange = 8f;

    private float _nextGatherScan;

    private bool TryGatherNearby()
    {
        if (!CanSweepLoot()) return false;
        if (Time.time < _nextGatherScan) return false;
        _nextGatherScan = Time.time + ShelfScanInterval;

        StructureInfo best = null;
        bool bestHarvestable = false;
        float bestDistance = float.MaxValue;
        EntityScan.ForEach(transform.position, GatherRange,
            info => info is StructureInfo { Destroyed: false, IsGatherable: true } job &&
                    IsResourceJob(job) && job.IsWorkJob && !IsBeyondPartyRange(job.position) &&
                    !IsJobClaimed(job) && CanWork(job),
            info =>
            {
                StructureInfo job = (StructureInfo)info;
                bool harvestable = job is HarvestableInfo;
                if (!harvestable && bestHarvestable) return;
                if (harvestable && !bestHarvestable)
                {
                    bestHarvestable = true;
                    bestDistance = float.MaxValue;
                }
                float distance = Vector3.Distance(transform.position, job.position);
                if (distance >= bestDistance) return;
                bestDistance = distance;
                best = job;
            });
        if (best == null) return false;

        Info.WorkOrder = best;
        Info.DeclinedWork = null;
        Info.Target = best;
        Info.ActionType = IActionType.Hit;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private bool IsJobClaimed(StructureInfo job)
    {
        if (Save.Inst?.players == null) return false;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player == Info || player.Destroyed) continue;
            if (player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (ReferenceEquals(player.Target, job)) return true;
            if (player != Main.PlayerInfo && ReferenceEquals(player.WorkOrder, job)) return true;
        }
        return false;
    }

    private bool CanWork(StructureInfo job)
    {
        if (job is HarvestableInfo harvestable)
        {
            HarvestableDefinition definition = HarvestableRegistry.Get(harvestable.id);
            if (definition == null || definition.RequiredTool == OperationType.None || harvestable.RegrowTimer > 0f)
                return false;
            return HasToolFor(Info.Storage, definition.RequiredTool, 1);
        }
        if (job.operationType == OperationType.None) return false;
        return HasToolFor(Info.Storage, job.operationType, job.threshold);
    }

    private bool FollowLeader()
    {
        if (!IsCurrentState<DefaultState>()) return false;
        if (Leader is not PlayerInfo leader) return false;
        Info.Target = leader;
        Info.ActionType = IActionType.Follow;
        return true;
    }

    private MobInfo EngagedEnemy
    {
        get
        {
            MobInfo enemy = Info.Target as MobInfo;
            if (enemy == null || enemy.Destroyed) return null;
            if (enemy.Burrowing)
            {
                Info.CancelTarget();
                return null;
            }
            return IsThreat(enemy) ? enemy : null;
        }
    }

    private bool TryEngageEnemy(MobInfo engaged = null)
    {
        MobInfo enemy = engaged;
        if (enemy == null)
        {
            if (Leader is not PlayerInfo leader || IsBeyondPartyRange(transform.position)) return false;

            enemy = FindNearestThreat();
            if (enemy == null || IsBeyondPartyRange(enemy.position) ||
                Vector3.Distance(leader.position, enemy.position) > Sight) return false;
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
        if (Info.WorkOrder is not { Destroyed: false } job || !IsResourceJob(job))
        {
            Info.WorkOrder = null;
            return false;
        }

        if (IsBeyondPartyRange(job.position))
        {
            if (Info.IsWorking) Info.CancelTarget();
            Info.WorkOrder = null;
            return false;
        }

        if (IsBlind && Vector3.Distance(transform.position, job.position) > DarkSight) return false;

        if (!EquipToolFor(job))
        {
            if (TryFetchFromRack(slot => WorkToolScore(slot, job.operationType))) return true;
            Info.WorkOrder = null;
            return false;
        }

        Info.Target = job;
        Info.ActionType = IActionType.Hit;
        return true;
    }

    private bool TryAssistLeaderWork()
    {
        if (Leader is not { } leader || !leader.IsWorking) return false;
        if (leader.Target is not StructureInfo job || job.Destroyed || !IsResourceJob(job) || !job.IsWorkJob) return false;
        if (ReferenceEquals(job, Info.DeclinedWork)) return false;
        if (IsBeyondPartyRange(job.position)) return false;
        if (!EquipToolFor(job))
        {
            if (!TryFetchFromRack(slot => WorkToolScore(slot, job.operationType))) return false;
            Info.WorkOrder = job;
            return true;
        }
        Info.WorkOrder = job;
        Info.DeclinedWork = null;
        Info.Target = job;
        Info.ActionType = IActionType.Hit;
        return true;
    }

    private bool IsThreat(MobInfo mob)
    {
        if (mob == null || mob.Destroyed || mob.Burrowing) return false;
        return mob.HitboxType == HitboxType.Enemy || mob.HostileToPlayers;
    }

    private MobInfo FindNearestThreat()
    {
        return EntityScan.FindNearest(transform.position, Sight, i => i is MobInfo m && IsThreat(m)) as MobInfo;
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

    private const float ToolRackRange = 6f;

    private const float CarriageRange = 8f;

    private const float ShelfScanInterval = 0.5f;

    private float _nextShelfScan;

    private float _nextToolRackScan;

    private const float ToolShareInterval = 0.5f;

    private float _nextToolShare;

    private bool TryShareTool()
    {
        if (!Helper.IsHost() || !CanSweepLoot()) return false;

        if (Info.ActionType == IActionType.Store && Info.Target is PlayerInfo { Destroyed: false })
            return true;

        if (Time.time < _nextToolShare) return false;
        _nextToolShare = Time.time + ToolShareInterval;

        if (!TryFindToolShare(out ItemSlot spare, out PlayerInfo recipient)) return false;

        Info.Target = recipient;
        Info.ActionType = IActionType.Store;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private bool TryFindToolShare(out ItemSlot spare, out PlayerInfo recipient)
    {
        spare = null;
        recipient = null;
        int bestNeed = 0;
        float bestDistance = float.MaxValue;

        foreach (ItemSlot slot in Info.Storage.List)
        {
            if (ReferenceEquals(slot, Info.Equipment) || !IsSpareTool(slot)) continue;
            if (slot.Info?.ProjectileInfo == null) continue;

            foreach (PlayerInfo player in PartyMembers())
            {
                if (IsBeyondPartyRange(player.position) || !player.Storage.CanFit(slot)) continue;
                if (IsToolDeliveryClaimed(player, slot)) continue;

                int need = ToolNeedScore(player, slot);
                if (need <= 0 || need < bestNeed) continue;

                float distance = Vector3.Distance(transform.position, player.position);
                if (need == bestNeed && distance >= bestDistance) continue;

                bestNeed = need;
                bestDistance = distance;
                spare = slot;
                recipient = player;
            }
        }
        return spare != null;
    }

    private IEnumerable<PlayerInfo> PartyMembers()
    {
        if (Save.Inst?.players == null) yield break;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player == Info || player.Destroyed) continue;
            if (player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (player.Storage == null) continue;
            yield return player;
        }
    }

    private bool IsToolDeliveryClaimed(PlayerInfo recipient, ItemSlot slot)
    {
        if (Save.Inst?.players == null) return false;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player == Info || player.Destroyed) continue;
            if (player.Target != recipient || player.ActionType != IActionType.Store) continue;
            foreach (ItemSlot carried in player.Storage.List)
            {
                if (carried is not { Stack: > 0 } || carried.Info?.ProjectileInfo == null) continue;
                if (ReferenceEquals(carried, player.Equipment) || !IsSpareTool(player.Storage, player.Equipment, carried))
                    continue;
                if (ToolNeedScore(recipient, carried) > 0) return true;
            }
        }
        return false;
    }

    private int ToolNeedScore(PlayerInfo player, ItemSlot tool)
    {
        ProjectileInfo projectile = tool.Info?.ProjectileInfo;
        if (projectile == null || player.Storage == null) return 0;

        int need = 0;
        OperationType operation = projectile.OperationType;
        if (projectile.Breaking > 0 && !HasToolFor(player.Storage, operation, projectile.Breaking))
        {
            need = 40;
            if (player.WorkOrder is StructureInfo order && order.operationType == operation)
                need = 160;
            else if (PartyOperation == operation)
                need = 120;
        }
        if (projectile.Damage > 0 && !player.Storage.HasWeapon() &&
            AmmoRegistry.CanPay(tool.ID, projectile, player.Storage))
            need = Mathf.Max(need, 60);
        return need;
    }

    private OperationType PartyOperation =>
        Leader is { IsWorking: true, Target: StructureInfo job } && IsResourceJob(job)
            ? job.operationType
            : OperationType.None;

    private static bool HasToolFor(Storage storage, OperationType operation, int breaking)
    {
        foreach (ItemSlot slot in storage.List)
        {
            if (slot is not { Stack: > 0 } || slot.Info?.ProjectileInfo is not { } projectile) continue;
            if (projectile.OperationType == operation && projectile.Breaking >= breaking) return true;
        }
        return false;
    }

    private bool TryStoreLootInContainer()
    {
        if (!Helper.IsHost()) return false;
        if (!CanSweepLoot()) return false;
        if (Time.time < _nextShelfScan) return false;
        _nextShelfScan = Time.time + ShelfScanInterval;

        if (!Info.Storage.List.Exists(IsStorableCarried)) return false;

        var deposit = FindDepositTarget(ID.Carriage, CanDepositAnythingTo, CarriageRange);
        deposit ??= FindDepositTarget(IsChest, CanDepositAnythingTo, ShelfRange);
        if (deposit == null) return false;

        Info.Target = deposit;
        Info.ActionType = IActionType.Store;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private static bool IsChest(Info info) =>
        info is ContainerInfo { id: ID.Chest or ID.WoodenCrate or ID.Shelf };

    private Info FindDepositTarget(ID id, System.Func<Storage, bool> canDeposit, float range) =>
        FindDepositTarget(i => i.id == id, canDeposit, range);

    private Info FindDepositTarget(System.Func<Info, bool> match, System.Func<Storage, bool> canDeposit, float range)
    {
        return EntityScan.FindNearest(transform.position, range,
            i => match(i) && !i.Destroyed && InStoreReach(i.position) &&
                 i.Container is Storage storage && canDeposit(storage));
    }

    private bool TryTidyToolRack()
    {
        if (!Helper.IsHost()) return false;
        if (Time.time < _nextToolRackScan) return false;
        _nextToolRackScan = Time.time + ShelfScanInterval;

        if (!Info.Storage.HasWeapon() && TryFetchFromRack(RackWeaponScore)) return true;
        if (!CanSweepLoot()) return false;
        return TryStoreSpareTools();
    }

    private bool TryFetchFromRack(System.Func<ItemSlot, int?> score)
    {
        if (IsBlind) return false;

        Info rack = FindDepositTarget(ID.ToolRack,
            storage => storage.List.Exists(slot =>
                slot is { Stack: > 0 } && score(slot) != null && Info.Storage.CanFit(slot)),
            ToolRackRange);
        if (rack == null) return false;

        Info.Target = rack;
        Info.ActionType = IActionType.Take;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private bool TryStoreSpareTools()
    {
        if (!Info.Storage.List.Exists(IsSpareTool)) return false;

        Info rack = FindDepositTarget(ID.ToolRack,
            storage => Info.Storage.List.Exists(slot => IsSpareTool(slot) && storage.CanFit(slot)),
            ToolRackRange);
        if (rack == null) return false;

        Info.Target = rack;
        Info.ActionType = IActionType.Store;
        Info.PathingStatus = PathingStatus.Pending;
        return true;
    }

    private static int? WorkToolScore(ItemSlot slot, OperationType operation)
    {
        ProjectileInfo projectile = slot.Info?.ProjectileInfo;
        return projectile != null && projectile.OperationType == operation && projectile.Breaking > 0
            ? projectile.Breaking
            : null;
    }

    private int? RackWeaponScore(ItemSlot slot)
    {
        ProjectileInfo projectile = slot.Info?.ProjectileInfo;
        if (projectile == null || projectile.Damage < 1) return null;
        return AmmoRegistry.CanPay(slot.ID, projectile, Info.Storage) ? projectile.Damage : null;
    }

    private bool IsSpareTool(ItemSlot slot) =>
        IsSpareTool(Info.Storage, Info.Equipment, slot);

    private static bool IsSpareTool(Storage storage, ItemSlot equipment, ItemSlot slot)
    {
        if (slot is not { Stack: > 0, Info: { Type: ItemType.Tool } item }) return false;
        if (ReferenceEquals(slot, equipment) || item.StackSize > 1) return false;

        ProjectileInfo projectile = item.ProjectileInfo;
        if (projectile == null) return false;

        bool needGathering = projectile.Breaking > 0;
        bool needCombat = projectile.Damage > 0;
        int index = storage.List.IndexOf(slot);

        for (int i = 0; i < storage.List.Count; i++)
        {
            if (i == index) continue;
            ItemSlot other = storage.List[i];
            if (other is not { Stack: > 0, Info: { Type: ItemType.Tool } otherItem }) continue;

            ProjectileInfo otherProjectile = otherItem.ProjectileInfo;
            if (otherProjectile == null) continue;
            if (needGathering && (otherProjectile.OperationType != projectile.OperationType ||
                                  otherProjectile.Breaking < projectile.Breaking)) continue;
            if (needCombat && (otherProjectile.Damage < projectile.Damage ||
                               !AmmoRegistry.CanPay(other.ID, otherProjectile, storage))) continue;

            if (ReferenceEquals(other, equipment)) return true;
            if (i < index) return true;
            if (needGathering && otherProjectile.Breaking > projectile.Breaking) return true;
            if (needCombat && otherProjectile.Damage > projectile.Damage) return true;
        }
        return false;
    }

    public void TakeEquipment(Storage rack)
    {
        if (rack == null) return;

        OperationType operation = Info.WorkOrder is StructureInfo job ? job.operationType : OperationType.None;
        bool moved = operation != OperationType.None && !Info.Storage.SetTool(operation) &&
                     TakeFromRack(rack, slot => WorkToolScore(slot, operation));
        if (!moved && !Info.Storage.HasWeapon())
            moved = TakeFromRack(rack, RackWeaponScore);
        if (!moved || !Helper.IsHost()) return;

        Particle.Create(rack.info.position + new Vector3(0f, 0.6f, 0f), Particles.Dust, false);
    }

    private bool TakeFromRack(Storage rack, System.Func<ItemSlot, int?> score)
    {
        ItemSlot best = null;
        int bestScore = 0;
        foreach (ItemSlot slot in rack.List)
        {
            if (slot is not { Stack: > 0 } || slot.Info?.Type != ItemType.Tool) continue;
            int? value = score(slot);
            if (value == null || value <= bestScore) continue;
            best = slot;
            bestScore = value.Value;
        }
        if (best == null) return false;

        ItemSlot taken = new ItemSlot(best.ID) { Modifier = best.Modifier, Durability = best.Durability };
        if (!Info.Storage.CanFit(taken)) return false;

        best.Stack--;
        if (best.Stack <= 0) best.clear();
        rack.NotifyChanged();
        Info.Storage.AddItem(taken);
        return true;
    }

    private bool InStoreReach(Vector3 point) =>
        Leader is PlayerInfo leader && Vector3.Distance(leader.position, point) <= PartyRange - 2f;

    private bool CanDepositAnythingTo(Storage wagon) =>
        Info.Storage.List.Exists(slot =>
            IsStorableCarried(slot) && wagon.CanFit(slot));

    private bool IsStorableCarried(ItemSlot slot) =>
        HasStorableLoot(slot) && !ReferenceEquals(slot, Info.Equipment);

    public void StoreLoot(Storage shelf)
    {
        if (shelf == null) return;

        bool rack = shelf.info is ContainerInfo { id: ID.ToolRack };
        bool moved = false;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            bool storable = rack ? IsSpareTool(slot) : IsStorableCarried(slot);
            if (!storable) continue;
            if (shelf.TryStore(slot)) moved = true;
        }
        if (!moved) return;

        Info.Storage.NotifyChanged();

        if (Helper.IsHost())
        {
            Vector3 at = shelf.info != null ? shelf.info.position : transform.position;
            Particle.Create(at + new Vector3(0f, 0.6f, 0f), Particles.Dust, false);
        }
    }

    private static bool HasStorableLoot(ItemSlot slot) =>
        slot is { Stack: > 0 } && slot.Info != null &&
        slot.Info.Type is ItemType.Material or ItemType.Block;

    private const float OrganizeInterval = 1f;

    private float _nextOrganize;

    private bool TryHandOffSurplus()
    {
        if (!Helper.IsHost() || !CanSweepLoot()) return false;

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
        !ReferenceEquals(slot, Info.Equipment) &&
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
        if (!recipient.Storage.TryStore(gift)) return;
        Info.Storage.NotifyChanged();
    }

    public void HandOver(PlayerInfo recipient)
    {
        if (recipient?.Storage == null) return;

        ItemSlot gift = FindNeededTool(recipient);
        if (gift == null)
        {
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
        }
        if (gift != null) Give(recipient, gift);
    }

    private ItemSlot FindNeededTool(PlayerInfo recipient)
    {
        ItemSlot best = null;
        int bestNeed = 0;
        foreach (ItemSlot slot in Info.Storage.List)
        {
            if (ReferenceEquals(slot, Info.Equipment) || !IsSpareTool(slot)) continue;
            if (!recipient.Storage.CanFit(slot)) continue;
            int need = ToolNeedScore(recipient, slot);
            if (need <= bestNeed) continue;
            bestNeed = need;
            best = slot;
        }
        return best;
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
        if (Info.IsLatched && Info.CanAttack) Info.SwingOffLatches();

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
