using Mirror;
using UnityEngine;

class MobChaseAction : MobState {
    public override void OnEnterState()
    {
        if (Info.Target != null)
        { 
            Module<PathingModule>().SetTarget(PathingTarget.Target);
        } 
        else
            Machine.SetState<DefaultState>();
    }
    
    public override void OnUpdateState() {
        // Teleport followers to target if out of logic range
        if (Info.ActionType == IActionType.Follow && Info.Target?.Machine != null &&
            Vector3.Distance(Machine.transform.position, Info.Target.position) > Scene.LogicDistance)
        {
            Machine.transform.position = Info.Target.position;
            return;
        }

        if (Main.PlayerInfo == Info && !Info.ActionType.IsPickUpOrInteract() && !PlayerMachine.IsRallyDriving(Info as PlayerInfo))
        {
            Info.CancelTarget();
            return;
        }
        float engageRange = GetEngageRange();
        if (Info.ActionType != IActionType.PickUp && Info.IsGrounded &&
            (Info.Target == null || Info.TargetDistance < engageRange))
            Info.PathingStatus = PathingStatus.Reached;

        // Target died/cleared or we're stuck — drop it and let the brain pick the next action.
        if (Info.Target == null || Info.PathingStatus == PathingStatus.Stuck)
        {
            Info.CancelTarget();
            return;
        }
        if (Info.PathingStatus != PathingStatus.Reached) return;

        if (PlayerMachine.IsRallyDriving(Info as PlayerInfo))
        {
            Info.Direction = Vector3.zero;
            return;
        }

        switch (Info.ActionType)
        {
            case IActionType.Interact when Info.Target.Machine.gameObject.activeSelf:
                (Info.Target.Machine as IActionSecondaryInteract).OnActionSecondary(Info);
                Info.CancelTarget();
                break;
            case IActionType.PickUp when !Info.Target.Destroyed:
            {
                string targetUid = Info.Target.uid;
                if (Machine is PlayerMachine player)
                    player.MakeRoomForPickup(Info.Target as ItemInfo);
                (Info.Target as ItemInfo).OnActionSecondary(Info);
                Info.CancelTarget();
                // Client: queue destroy UID so the host removes the item server-side
                if (!Helper.IsHost() && NetworkClient.isConnected)
                    PlayerSync.SetPendingDestroyUid(targetUid);
                Machine.SetState<EquipSelectState>();
                break;
            }
            case IActionType.Store when Info.Target is { Destroyed: false } target && Machine is PlayerMachine player:
                if (target is PlayerInfo recipient) player.HandOver(recipient);
                else if (target.Container is { } storage) player.StoreLoot(storage);
                Info.CancelTarget();
                Machine.SetState<EquipSelectState>();
                break;
            case IActionType.Take when Info.Target is { Destroyed: false } target && Machine is PlayerMachine player:
                if (target.Container is { } rack) player.TakeEquipment(rack);
                Info.CancelTarget();
                Machine.SetState<EquipSelectState>();
                break;
            case IActionType.Hit or IActionType.Dig when !Info.Target.Destroyed:
                ((EntityMachine)Machine).Attack();
                break;
            default:
                Info.CancelTarget();
                break;
        }
    } 

    // How close the target must be before this action triggers:
    // followers trail closely, melee hits at arm's reach, ranged weapons fire from range.
    private float GetEngageRange()
    {
        if (Info.ActionType == IActionType.Follow) return Info.DistFollow;
        if (Info.ActionType != IActionType.Store && Info.ActionType != IActionType.Take &&
            Info.Equipment != null && Info.Equipment.Info.Gesture == ItemGesture.Shoot) return Info.DistRanged;
        return Info.DistAttack;
    }
}