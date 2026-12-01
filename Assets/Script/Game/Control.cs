using System;
using Mirror;
using UnityEngine;
 
[Serializable]
public class Control
{
    private const int InteractRange = 2;
    public static Control Inst = new Control(); 
    public static int CurrentPlayerIndex = 0;
    
    private static RaycastHit _mouseRaycastInfo;
    public static Vector3 MouseDirection;
    public static Vector3 MousePosition;
    public static Transform MouseTarget;
    public static int MouseLayer;
    public static bool HoverInteract;
    public static bool HoverEntity;
    private static Transform _dialogueSource;
    private static Transform _pendingInteract;
    
    public readonly ControlKey Inv = new (KeyCode.F3);
    public readonly ControlKey Map = new (KeyCode.M);
    public readonly ControlKey SwapChar = new (KeyCode.Tab);
    public readonly ControlKey Recall = new (KeyCode.H);
    public readonly ControlKey Pause = new (KeyCode.Escape);
    public readonly ControlKey FullScreen = new (KeyCode.F11);
    public readonly ControlKey RevealMap = new (KeyCode.F7);
    public readonly ControlKey ActionPrimary = new (KeyCode.Mouse0);
    public readonly ControlKey ActionSecondary = new (KeyCode.Mouse1);
    public readonly ControlKey ActionPrimaryNear = new (KeyCode.G);
    public readonly ControlKey ActionSecondaryNear = new (KeyCode.F);
    public readonly ControlKey terraform = new (KeyCode.B);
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
        PlayerInfo player = global::Save.Inst.players[i];
        if (player.IsDelver) return;

        Main.PlayerInfo = player;
        player.PathingStatus = PathingStatus.Stuck;
        GUIMain.StorageInv.Storage = player.Storage;
        GUIMain.StorageInv.SetVisible(player.HasInventory);
        Inventory.RefreshInventory();
        GUIBar.Update();
        GUIMain.SyncHudVisibility();
        CurrentPlayerIndex = i;
    }

    public static void SetNextPlayer()
    {
        if (global::Save.Inst == null || global::Save.Inst.players.Count == 0) return;
        if (Main.PlayerInfo != null && Main.PlayerInfo.Machine != null) return;

        for (int i = 0; i < global::Save.Inst.players.Count; i++)
        {
            PlayerInfo p = global::Save.Inst.players[i];
            if (p == null || p.Machine == null || p.Destroyed || p.IsDelver) continue;

            p.Resting = false;
            SetPlayer(i);
            if (Helper.IsHost()) PlayerSync.HostClaimPlayer(p.uid);
            return;
        }
    }

    public static void SwitchToPlayer(int i)
    {
        if (i < 0 || i >= global::Save.Inst.players.Count) return;
        if (i == CurrentPlayerIndex) return;

        PlayerInfo nextPlayer = global::Save.Inst.players[i];
        if (nextPlayer.IsDelver) return;
        if (nextPlayer.Resting)
        {
            nextPlayer.Resting = false;
            if (!Helper.IsHost()) PlayerSync.SendRest(nextPlayer.uid, false);
        }

        int prevIndex = CurrentPlayerIndex;
        PlayerInfo prev = global::Save.Inst.players[prevIndex];
        if (prev != null)
        {
            prev.Direction = Vector3.zero;
            prev.Velocity = new Vector3(0f, prev.Velocity.y, 0f);
            if (prev.ActionType.IsPickUpOrInteract())
            {
                prev.CancelTarget();
                prev.ActionType = IActionType.Follow;
            }
        }
        if (!GUICursor.Data.isEmpty() && prev?.Storage != null)
        {
            prev.Storage.AddItem(GUICursor.Data);
            GUICursor.UpdateCursorSlot();
        }
        SetPlayer(i);

        if (GUIMain.GUICraft != null && GUIMain.GUICraft.ActiveCraftInfo != null)
        {
            GUIMain.GUICraft.UseDefaultStorage();
            GUIMain.RefreshStorage();
        }

        if (!Helper.IsHost())
        {
            PlayerSync.SendClientPlayerBatch();
            return;
        }

        PlayerSync.HostReleasePlayer(prev.uid);
        PlayerSync.HostClaimPlayer(nextPlayer.uid);
    }
    
    public static void Update()
    {
        HoverInteract = false;
        HoverEntity = false;

        HandleSwapCharacter();

        if (Inst.FullScreen.KeyDown()) ToggleFullScreen();

        if (Inst.RevealMap.KeyDown() && World.Inst?.Map != null)
        {
            Audio.PlaySFX(SfxID.Text);
            World.Inst.Map.ToggleFullReveal();
        }

        if (Inst.Recall.KeyDown())
        {
            Audio.PlaySFX(SfxID.Text);
            PlayerMachine.RecallAllies();
        }

        if (GUIMain.Map is { IsOpen: true })
        {
            FloatingText.SetName(null);
            return;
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
        int prevIndex = CurrentPlayerIndex;
        int next = CurrentPlayerIndex;
        int count = global::Save.Inst.players.Count;
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            next = (next + 1) % count;
            if (next == prevIndex) break;
            var p = global::Save.Inst.players[next];
            if (p.Machine != null && !p.IsDelver) break;
        }
        if (next == prevIndex) return;

        Tutorial.OnSwap();
        SwitchToPlayer(next);
    }

    private static void ToggleFullScreen()
    {
        bool full = Screen.fullScreen;
        Screen.SetResolution(full ? 960 : 1920, full ? 540 : 1080, !full);
    }

    private static void HandleAttack()
    {
        if (!Inst.ActionPrimary.KeyDown() || GUIMain.IsHover || GUIMain.CursorActive) return;
        if (Main.PlayerInfo?.CanAttack != true) return;
        if (Main.PlayerInfo.Machine is not EntityMachine em) return;
        if (!Helper.IsHost() && !PlayerSync.CanLocalClientControl(Main.PlayerInfo.uid)) return;

        em.Attack();
    }

    private static void HandleActionButton(IActionSecondary near)
    {
        if (GUIMain.CursorActive) return;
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

    private static void HandleScroll()
    {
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
        if (GUIMain.CursorActive) return;

        bool clicked = Inst.ActionSecondary.KeyDown() && !GUIMain.IsHover;
        if (clicked && HandleDialogueClick()) return;
        if (clicked && TryTakeControl(MouseTarget)) return;

        HoverInteract = HoveringWorld() && !Dialogue.Showing && IsHoverInteractable(MouseTarget);
        HoverEntity = !Dialogue.Showing && IsHoverEntity(MouseTarget);

        if (clicked && HoveringWorld() && Main.PlayerInfo.Machine != null)
            RunInteract(MouseTarget);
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

    private static bool HoveringWorld() =>
        MouseTarget != null &&
        MouseTarget.gameObject != Main.Player &&
        Vector3.Distance(MousePosition, Main.ViewPortObject.transform.position) < InteractRange;

    private static void RunInteract(Transform target, bool queued = false)
    {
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
            if (!queued && !Main.PlayerInfo.Machine.IsCurrentState<DefaultState>() && !Dialogue.Showing) return;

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

    private static bool TryTakeControl(Transform target)
    {
        if (target == null || target.gameObject == Main.Player) return false;
        if (target.GetComponentInParent<EntityMachine>() is not { Info: PlayerInfo player }) return false;
        return GUIMain.PlayerList.TryControl(player);
    }

    private static void HandleRaycast()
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
                return;
            }
            ray = new Ray(thresholdPoint, ray.direction);
        }

        if (!Physics.Raycast(ray, out _mouseRaycastInfo))
        {
            MouseLayer = -1;
            MouseTarget = null;
            return;
        }

        MouseLayer = _mouseRaycastInfo.collider.includeLayers;
        MousePosition = _mouseRaycastInfo.point;
        MouseDirection = ray.direction;
        MouseTarget = MouseLayer != Main.MaskMap ? _mouseRaycastInfo.collider.transform : null;
    }
}
