using System;

[Serializable]
public class CarriageInfo : PassiveInfo
{
    public Storage Storage;

    public override Storage Container => Storage;

    public override void Initialize()
    {
        base.Initialize();
        Storage.info = this;
    }

    /// <summary>A mallet lifts the whole wagon back off the ground instead of cutting it up.
    /// Enemies and ordinary swings can't touch it.</summary>
    public override bool OnHitInternal(Projectile projectile)
    {
        if (!StructureInfo.IsDismantling(projectile.SourceInfo)) return false;
        Lift();
        return false;
    }

    private void Lift()
    {
        if (!Helper.IsHost()) return;
        Entity.SpawnItem(ID.Carriage, position);
        Destroy();
    }

    public override void Destroy()
    {
        if (Helper.IsHost()) Storage.DropAll(position);
        base.Destroy();
    }
}
