using UnityEngine;

public class BlockMachine : EntityMachine, IActionPrimaryResource, IActionSecondaryInteract
{
    public new BlockInfo Info => GetModule<BlockInfo>();
    public static Info CreateInfo() => new BlockInfo();

    public override void OnSetup()
    {
        bool miningBox = Info.id == ID.MiningBox;
        BlockPreview.Apply(gameObject, miningBox ? ID.OverlayBlock : Info.id, miningBox ? 1.04f : 1f);
    }
    
    public void OnActionSecondary(Info info)
    {
        bool isMiningBox = Info.id == ID.MiningBox;
        if (!isMiningBox) Entity.SpawnItem(Info.id, transform.position);
        Vector3Int coord = Vector3Int.FloorToInt(transform.position);
        Terraform.PendingBlocks.Remove(coord);
        Audio.PlaySFX(SfxID.Item, transform.position);
        Info.Destroy();
    }

    public override void Unload()
    {
        Terraform.PendingBlocks.Remove(Vector3Int.FloorToInt(transform.position));
        base.Unload();
    }
} 