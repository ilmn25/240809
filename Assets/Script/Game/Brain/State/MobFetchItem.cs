using UnityEngine;

public class MobFetchItem : MobState
{
    private const float PickupRadius = 1.2f;

    public override void OnEnterState()
    {
        Module<PathingModule>().SetTarget(PathingTarget.Target);
    }

    public override void OnUpdateState()
    {
        if (Info.Target is not ItemInfo item || item.Destroyed)
        {
            Info.CancelTarget();
            return;
        }

        if (Vector3.Distance(Machine.transform.position, item.position) <= PickupRadius)
        {
            if (Machine is IItemFetcher fetcher)
                fetcher.PickUp(item);
            return;
        }

        if (Info.PathingStatus != PathingStatus.Pending)
            Module<PathingModule>().SetTarget(PathingTarget.Target);
    }
}
