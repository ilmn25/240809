using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
 
[Serializable]
public class Control
{
    private const int InteractRange = 2;
    private const float HoverRange = 5f;
    public static Control Inst = new Control(); 
    public static int CurrentPlayerIndex = 0;
    
    private static RaycastHit _mouseRaycastInfo;
    public static Vector3 MouseDirection;
    public static Vector3 MousePosition;
    public static Transform MouseTarget;
    private static Collider _mouseCollider;
    public static int MouseLayer;
    public static bool HoverInteract;
    public static bool PrimaryOnUi => _primaryOnUi;
    public static bool HoverEntity;
    private static Transform _dialogueSource;
    private static Transform _pendingInteract;
    private static bool _primaryOnUi;
    
    public readonly ControlKey Inv = new (KeyCode.F3);
    public readonly ControlKey SwapChar = new (KeyCode.Tab);
    public readonly ControlKey Recall = new (KeyCode.H);
    public readonly ControlKey Pause = new (KeyCode.Escape);
    public readonly ControlKey FullScreen = new (KeyCode.F11);
    public readonly ControlKey ActionPrimary = new (KeyCode.Mouse0);
    public readonly ControlKey ActionSecondary = new (KeyCode.Mouse1);
    public readonly ControlKey ActionPrimaryNear = new (KeyCode.G);
    public readonly ControlKey ActionSecondaryNear = new (KeyCode.F);
    public readonly ControlKey OrbitLeft = new (KeyCode.Q);
    public readonly ControlKey OrbitRight = new (KeyCode.E);
    public readonly ControlKey CullUp = new (KeyCode.Mouse4);
    public readonly ControlKey CullDown = new (KeyCode.Mouse3);
    public readonly ControlKey Up = new (KeyCode.W);
    public readonly ControlKey Down = new (KeyCode.S);
    public readonly ControlKey Left = new (KeyCode.A);
    public readonly ControlKey Right = new (KeyCode.D);
    public readonly ControlKey Jump = new (KeyCode.Space); 
    public readonly ControlKey Sprint = new (KeyCode.LeftShift); 
    public readonly ControlKey Drop = new (KeyCode.R);
    public readonly ControlKey Hotbar1 = new (KeyCode.Alpha1);
    public readonly ControlKey Hotbar2 = new (KeyCode.Alpha2);
    public readonly ControlKey Hotbar3 = new (KeyCode.Alpha3);
    public readonly ControlKey Hotbar4 = new (KeyCode.Alpha4);
    public readonly ControlKey Hotbar5 = new (KeyCode.Alpha5);
    public readonly ControlKey Hotbar6 = new (KeyCode.Alpha6);
    public readonly ControlKey Hotbar7 = new (KeyCode.Alpha7);
    public readonly ControlKey Hotbar8 = new (KeyCode.Alpha8);
    public readonly ControlKey Hotbar9 = new (KeyCode.Alpha9);

    public static void Save()
    {
        Helper.FileSave(Inst, "KeyBinds");
    }

    public static void Load()
    {
        Inst = Helper.FileLoad<Control>("KeyBinds");
    }
    
    public static Vector2Int GetMovementAxis()
    {
        Vector2Int movement = new Vector2Int();
        if (Inst.Up.Key()) movement += Vector2Int.up;
        if (Inst.Down.Key()) movement += Vector2Int.down;
        if (Inst.Left.Key()) movement += Vector2Int.left;
        if (Inst.Right.Key()) movement += Vector2Int.right;
        return movement;
    }

    public static void Initialize()
    {
        Inst = Helper.FileLoad<Control>("KeyBinds") ?? new Control();
    }

    public static void SetPlayer(int i)
    {
        if (i < 0 || i >= global::Save.Inst.players.Count) return;
        BindPlayer(global::Save.Inst.players[i]);
    }

    private static void BindPlayer(PlayerInfo player)
    {
        Main.PlayerInfo = player;
        player.PathingStatus = PathingStatus.Stuck;
        if (player.Machine != null)
        {
            player.CancelTarget();
            player.ActionType = IActionType.Follow;
        }
        GUIMain.StorageInv.Storage = player.Storage;
        Inventory.RefreshInventory();
        GUIBar.Update();
        GUIMain.SyncHudVisibility();
        CurrentPlayerIndex = global::Save.Inst.players.IndexOf(player);
    }

    public static void SetNextPlayer()
    {
        if (global::Save.Inst == null || global::Save.Inst.players.Count == 0) return;
        if (Main.PlayerInfo != null && Main.PlayerInfo.Machine != null) return;

        foreach (PlayerInfo player in global::Save.Inst.players)
        {
            if (player == null || player.Machine == null || player.Destroyed || player.IsDelver) continue;
            BindPlayer(player);
            if (Helper.IsHost()) PlayerSync.HostClaimPlayer(player.uid);
            return;
        }
    }

    public static void SwitchToPlayer(PlayerInfo next)
    {
        if (next == null || next == Main.PlayerInfo) return;

        PlayerInfo previous = Main.PlayerInfo;
        if (previous != null)
        {
            previous.Direction = Vector3.zero;
            previous.Velocity = new Vector3(0f, previous.Velocity.y, 0f);
            if (previous.ActionType.IsPickUpOrInteract())
            {
                previous.CancelTarget();
                previous.ActionType = IActionType.Follow;
            }
        }
        if (!GUICursor.Data.isEmpty() && previous?.Storage != null)
        {
            previous.Storage.AddItem(GUICursor.Data);
            GUICursor.UpdateCursorSlot();
        }
        BindPlayer(next);

        if (GUIMain.GUICraft != null && GUIMain.GUICraft.ActiveCraftInfo != null)
            GUIMain.GUICraft.CloseMenu();

        if (!Helper.IsHost())
        {
            PlayerSync.SendClientPlayerBatch();
            return;
        }

        if (previous != null) PlayerSync.HostReleasePlayer(previous.uid);
        PlayerSync.HostClaimPlayer(next.uid);
    }
    
    public static void Update()
    {
        if (Inst.ActionPrimary.KeyDown()) _primaryOnUi = GUIMain.IsHover || GUIMain.PointerOverInteractiveUI();
        else if (!Inst.ActionPrimary.Key()) _primaryOnUi = false;

        HoverInteract = false;
        HoverEntity = false;
        FloatingText.SetHover(null);

        HandleSwapCharacter();

        if (Inst.FullScreen.KeyDown()) ToggleFullScreen();

        if (Inst.Recall.KeyDown())
        {
            Audio.PlaySFX(SfxID.Text);
            PlayerMachine.RecallAllies();
        }

        IActionSecondary near = GetNearestInteractable<IActionSecondary>(NotPlayer);
        IActionSecondary named = GetNearestInteractable<IActionSecondary>(NameVisible);

        HandlePendingInteraction();
        HandleActionButton(near);
        FloatingText.SetName(named is EntityMachine nameTarget ? nameTarget.Info : null);

        HandleScroll();
        HandleRaycast();
        HandleInput();
        HandleAttack();
    }

    private static void HandleSwapCharacter()
    {
        if (!Inst.SwapChar.KeyDown()) return;

        Audio.PlaySFX(SfxID.Text);
        List<PlayerInfo> players = ControllablePlayers();
        if (players.Count < 2) return;

        int current = players.IndexOf(Main.PlayerInfo);
        SwitchToPlayer(players[(current + 1) % players.Count]);
    }

    private static List<PlayerInfo> ControllablePlayers()
    {
        List<PlayerInfo> players = new List<PlayerInfo>();
        if (global::Save.Inst == null) return players;

        foreach (PlayerInfo player in global::Save.Inst.players)
            if (player != null && player.Machine != null && !player.Destroyed)
                players.Add(player);

        return players;
    }

    private static void ToggleFullScreen()
    {
        Settings.Inst.Fullscreen = !Screen.fullScreen;
        Settings.Apply();
    }

    private static void HandleAttack()
    {
        if (!Inst.ActionPrimary.KeyDown() || GUIMain.IsHover || GUIMain.PointerOverInteractiveUI() || GUIMain.CursorActive) return;
        if (ConstructionPalette.Placing || Terraform.ClickConsumed || PrimaryOnUi) return;
        if (Main.PlayerInfo?.CanAttack != true) return;
        if (Main.PlayerInfo.Machine is not EntityMachine em) return;
        if (!Helper.IsHost() && !PlayerSync.CanLocalClientControl(Main.PlayerInfo.uid)) return;

        em.Attack();
    }

    private static void HandleActionButton(IActionSecondary near)
    {
        if (GUIMain.CursorActive || PlayerRestrained) return;
        if (!Helper.IsHost() && NetworkClient.isConnected &&
            Main.PlayerInfo != null &&
            !PlayerSync.CanLocalClientControl(Main.PlayerInfo.uid))
            return;

        if (Inst.ActionPrimaryNear.KeyDown())
        {
            if (GetNearestInteractable<IActionPrimaryResource>() is not EntityMachine resource) return;
            Main.PlayerInfo.AcquireTarget(resource.Info);
        }
        else if (Inst.ActionSecondaryNear.KeyDown() && !Dialogue.Showing && near is EntityMachine machine)
        {
            if (near is IActionSecondaryInteract)
            {
                RunInteract(machine.transform);
                return;
            }

            if (Helper.IsHost() || NetworkClient.isConnected)
            {
                Main.PlayerInfo.Target = machine.Info;
                Main.PlayerInfo.ActionType = IActionType.PickUp;
            }
        }
    }

    private static bool NotPlayer(IActionSecondary target) =>
        target is not EntityMachine machine || machine.Info is not PlayerInfo;

    private static bool NameVisible(IActionSecondary target) =>
        target is EntityMachine machine && IsNamed(machine.Info);

    private static bool IsNamed(Info info) =>
        (info is MobInfo and not PlayerInfo) || (info is StructureInfo and not BlockInfo);

    private static T GetNearestInteractable<T>(Func<T, bool> filter = null) where T : class, IAction
    {
        Vector3 origin = Main.Player.transform.position;
        Collider[] hitColliders = Physics.OverlapBox(origin, Vector3.one * InteractRange, Quaternion.identity, Main.MaskEntity);
        float nearest = InteractRange * InteractRange;
        T nearTarget = null;

        foreach (Collider collider in hitColliders)
        {
            if (collider.gameObject == Main.Player) continue;
            if (collider.GetComponent<T>() is not T target) continue;
            if (target is EntityMachine { Info: ItemInfo { CanPickUp: false } }) continue;
            if (filter != null && !filter(target)) continue;

            float distance = Helper.SquaredDistance(collider.transform.position, origin);
            if (distance >= nearest) continue;

            nearest = distance;
            nearTarget = target;
        }
        return nearTarget;
    }

    private static bool PlayerRestrained => Main.PlayerInfo is { IsRestrained: true };

    private static void HandleScroll()
    {
        if (PlayerRestrained) return;
        float scroll = Input.GetAxis("Mouse ScrollWheel"); 
        if (scroll == 0) return;

        if (Input.GetKey(KeyCode.LeftAlt))
        {
            ViewPort.HandleScrollInput(scroll);
        }
        else
        {
            Inventory.HandleScrollInput(scroll);
        }
    }
    
    private static void HandleInput()
    {
        if (GUIMain.CursorActive || ConstructionPalette.ClickConsumed) return;

        if (GUIMain.Showing && GUIMain.GUICraft.Mode == TradeMode.Pick &&
            Inst.ActionSecondary.KeyDown())
        {
            ConstructionPalette.Leave();
            return;
        }

        bool clicked = Inst.ActionSecondary.KeyDown() && !GUIMain.IsHover && !GUIMain.PointerOverInteractiveUI();
        if (clicked && HandleDialogueClick()) return;

        HoverInteract = HoveringWorld() && !Dialogue.Showing && IsHoverInteractable(MouseTarget);
        HoverEntity = !Dialogue.Showing && IsHoverEntity(MouseTarget);
        FloatingText.SetHover(HoveredInfo());

        if (clicked && HoveringWorld() && Main.PlayerInfo.Machine != null && !PlayerRestrained)
            RunInteract(MouseTarget);
    }

    private static Info HoveredInfo()
    {
        if (GUIMain.IsHover || Dialogue.Showing || MouseTarget == null) return null;
        if (Vector3.Distance(MousePosition, Main.ViewPortObject.transform.position) > HoverRange) return null;
        Info info = MouseTarget.GetComponentInParent<EntityMachine>()?.Info;
        return info == Main.PlayerInfo ? null : info;
    }

    private static bool HandleDialogueClick()
    {
        bool boxBusy = Dialogue.Showing || (Main.GUIDialogue != null && Main.GUIDialogue.activeSelf);
        if (!boxBusy) return false;

        bool sameSpeaker = _dialogueSource != null && _dialogueSource == MouseTarget;
        if (sameSpeaker && !Dialogue.ChoicesActive) return true;

        Dialogue.Show(false);
        _dialogueSource = null;

        if (!sameSpeaker && HoveringWorld() && IsHoverInteractable(MouseTarget))
            _pendingInteract = MouseTarget;

        return true;
    }

    private static bool HoveringWorld()
    {
        if (MouseTarget == null || MouseTarget.gameObject == Main.Player) return false;
        Vector3 player = Main.ViewPortObject.transform.position;
        return Vector3.Distance(_mouseCollider.bounds.ClosestPoint(player), player) < InteractRange;
    }

    private static void RunInteract(Transform target, bool queued = false)
    {
        if (PlayerRestrained) return;
        if (!target.TryGetComponent<IActionSecondary>(out var action)) return;

        if (action is IActionSecondaryPickUp && action is EntityMachine { Info: ItemInfo itemInfo })
        {
            if (!itemInfo.CanPickUp) return;
            if (!queued && (Dialogue.Showing || !Main.PlayerInfo.Machine.IsCurrentState<DefaultState>())) return;

            Main.PlayerInfo.Target = itemInfo;
            Main.PlayerInfo.ActionType = IActionType.PickUp;
        }
        else if (action is IActionSecondaryInteract interact)
        {
            _dialogueSource = target;
            interact.OnActionSecondary(Main.PlayerInfo);
        }
    }

    private static void HandlePendingInteraction()
    {
        if (_pendingInteract == null) return;

        if (Dialogue.Showing)
        {
            _pendingInteract = null;
            return;
        }
        if (Main.GUIDialogue != null && Main.GUIDialogue.activeSelf) return;

        Transform target = _pendingInteract;
        _pendingInteract = null;
        if (Main.PlayerInfo?.Machine == null) return;

        RunInteract(target, true);
    }

    public static bool CursorOverEmptiness()
    {
        HandleRaycast();
        return !IsCursorOnInteractable();
    }

    public static void UpdateMouseTarget(bool ignoreEntities = false) => HandleRaycast(ignoreEntities);

    private static bool IsCursorOnInteractable() =>
        MouseTarget != null && IsHoverInteractable(MouseTarget);

    private static bool IsHoverInteractable(Transform target)
    {
        if (!target.TryGetComponent<IActionSecondary>(out IActionSecondary action)) return false;

        if (action is IActionSecondaryPickUp)
        {
            if (action is not EntityMachine machine || machine.Info is not ItemInfo itemInfo) return false;
            return itemInfo.CanPickUp;
        }

        return action is IActionSecondaryInteract;
    }

    private static bool IsHoverEntity(Transform target)
    {
        if (target == null || target.gameObject == Main.Player) return false;
        if (target.GetComponentInParent<EntityMachine>() is not { } machine) return false;
        return machine.Info is MobInfo;
    }

    private static void HandleRaycast(bool ignoreEntities = false)
    {
        Ray ray = Main.Camera.ScreenPointToRay(Input.mousePosition);

        if (MapCull.YCheck)
        {
            float yThreshold = MapCull.YThreshold + 0.05f;
            Vector3 thresholdPoint = ray.origin + ray.direction * ((yThreshold - ray.origin.y) / ray.direction.y);

            if (NavMap.Get(Vector3Int.FloorToInt(thresholdPoint) + Vector3Int.down) != NavMap.Air)
            {
                MouseLayer = Main.MaskMap;
                MousePosition = Vector3Int.FloorToInt(thresholdPoint);
                MouseDirection = Vector3.down;
                MouseTarget = null;
                _mouseCollider = null;
                return;
            }
            ray = new Ray(thresholdPoint, ray.direction);
        }

        bool hit = ignoreEntities
            ? Physics.Raycast(ray, out _mouseRaycastInfo, Mathf.Infinity, Main.MaskMap)
            : Physics.Raycast(ray, out _mouseRaycastInfo);
        if (!hit)
        {
            MouseLayer = -1;
            MouseTarget = null;
            _mouseCollider = null;
            return;
        }

        MouseLayer = _mouseRaycastInfo.collider.includeLayers;
        MousePosition = _mouseRaycastInfo.point;
        MouseDirection = ray.direction;
        MouseTarget = MouseLayer != Main.MaskMap ? _mouseRaycastInfo.collider.transform : null;
        _mouseCollider = MouseTarget != null ? _mouseRaycastInfo.collider : null;
    }
}
