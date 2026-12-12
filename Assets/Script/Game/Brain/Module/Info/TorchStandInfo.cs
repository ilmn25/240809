using System;

[Serializable]
public class TorchStandInfo : FurnitureInfo
{
    public int TorchDurability;
    public bool HasTorch => TorchDurability > 0;

    protected override bool CanDismantleNow => !HasTorch;
    protected override string DismantleBlockedMessage => "I should take the torch out first.";
}
