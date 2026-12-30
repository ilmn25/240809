using UnityEngine;

public class TorchStandMachine : FurnitureMachine, IActionSecondaryInteract
{
    public new TorchStandInfo Info => GetModule<TorchStandInfo>();

    protected override Color PointLightColor => Torch.Color;
    protected override float PointLightRange => Torch.LightRange;

    public static Info CreateInfo()
    {
        return new TorchStandInfo
        {
            Loot = ID.TorchStand,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        RefreshVisuals();
    }

    public void OnActionSecondary(Info info)
    {
        if (info is not PlayerInfo player || player.Storage == null) return;

        if (Info.HasTorch)
            TakeTorch(player);
        else
            InsertTorch(player);
    }

    private void InsertTorch(PlayerInfo player)
    {
        ItemSlot held = player.HeldSlot;
        if (!Torch.IsLit(held))
        {
            BarkModule.Warn("I need a lit torch to put in this stand.");
            return;
        }

        Info.TorchDurability = held.Durability;
        held.Stack--;
        if (held.Stack <= 0) held.clear();
        player.Storage.NotifyChanged();
        Apply();
        SwingFromInteraction();
    }

    private void TakeTorch(PlayerInfo player)
    {
        if (!player.Storage.CanFit(new ItemSlot(ID.Torch) { Durability = Info.TorchDurability }))
        {
            BarkModule.Warn("My bag is full.");
            return;
        }

        player.Storage.AddItem(new ItemSlot(ID.Torch) { Durability = Info.TorchDurability });
        Info.TorchDurability = 0;
        Apply();
        SwingFromInteraction();
    }

    private void Apply()
    {
        RefreshVisuals();
        TorchStandSync.Send(this, Info);
    }

    public void ApplyState(int durability)
    {
        Info.TorchDurability = durability;
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        bool lit = Info.HasTorch;
        Info.GlowOn = lit;
        SetAttachment(lit ? Cache.LoadSprite("Sprite/" + ID.Torch) : null, lit);
    }
}
