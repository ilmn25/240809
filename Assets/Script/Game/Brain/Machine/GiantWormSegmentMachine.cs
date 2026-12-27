using UnityEngine;

public class GiantWormSegmentMachine : MobMachine
{
    private WormBodyModule _owner;
    private Collider _collider;

    public static new Info CreateInfo()
    {
        return new GiantWormSegmentInfo
        {
            HealthMax = 20,
            KnockBackResistance = 0f,
            CharSprite = ID.GiantWorm,
            DeathSfx = SfxID.Thunder,
        };
    }

    public override void OnStart()
    {
        AddModule(new SpriteOrbitModule());
        _collider = GetComponent<Collider>();
    }

    public void SetOwner(WormBodyModule owner) => _owner = owner;

    public bool OwnedBy(WormBodyModule owner) => _owner == owner;

    public void SetVisible(bool visible)
    {
        Info.SpriteCharRenderer.enabled = visible;
        if (_collider != null) _collider.enabled = visible;
    }

    public void Die()
    {
        WormBodyModule owner = _owner;
        _owner = null;
        Info.Destroy();
        owner?.OnSegmentKilled(this);
    }
}

[System.Serializable]
public class GiantWormSegmentInfo : EnemyInfo
{
    protected override void OnUpdate()
    {
        if (!Helper.IsHost() || Destroyed || Health > 0) return;
        ((GiantWormSegmentMachine)Machine).Die();
    }
}
