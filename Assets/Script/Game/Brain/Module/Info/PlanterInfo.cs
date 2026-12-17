using System;
using UnityEngine;

[Serializable]
public class PlanterInfo : SpriteStructureInfo
{
    public ID HarvestID = ID.Wood;
    public int HarvestMin = 1;
    public int HarvestMax = 1;
    public int GrowAtDay = -1;
    public bool IsPlanted;
    public bool IsWatered;
    public bool IsGrown;

    [NonSerialized] private bool _harvestedThisHit;

    // Don't lift a planter out from under a crop that's still in it.
    protected override bool CanDismantleNow => !IsPlanted;
    protected override string DismantleBlockedMessage => "I should clear it out first.";

    protected override string Status
    {
        get
        {
            string crop = Helper.ToDisplayName(HarvestID);
            if (IsGrown) return crop + " ready";
            if (!IsPlanted) return "Empty";
            return IsWatered ? crop + " growing" : crop + " needs water";
        }
    }

    public override string WorldStatus => IsPlanted ? Status : null;

    public override Color WorldStatusColor =>
        IsGrown ? new Color(1f, 0.9f, 0.45f) :
        IsWatered ? new Color(0.65f, 0.95f, 0.6f) :
        new Color(0.6f, 0.85f, 1f);

    public override string HoverDetails =>
        IsPlanted ? (IsGrown ? Status + " — hit to harvest" : Status + (IsWatered ? "" : " — water it"))
        : "RMB: plant seeds";

    public override bool OnHitInternal(Projectile projectile)
    {
        if (IsGrown && projectile.SourceInfo is PlayerInfo { Equipment: not null } &&
            Machine is PlanterMachine planter)
        {
            _harvestedThisHit = true;
            planter.Harvest();
            return true;
        }
        return base.OnHitInternal(projectile);
    }

    public override void AbstractHit(Projectile projectile)
    {
        if (_harvestedThisHit)
        {
            _harvestedThisHit = false;
            return;
        }
        base.AbstractHit(projectile);
    }
}
