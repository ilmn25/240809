using UnityEngine;

public class MercenaryMachine : ContractableNPCMachine
{
    public const int HireCost = 5 * Trade.CopperPerSilver;

    public MercenaryTentMachine Tent;

    public override string Announce => "A mercenary is waiting by the tent...";
    protected override string Greeting => "\"Looking for a blade?\"";
    protected override string Backstory => "\"I fight for coin. Simple as that.\"";
    protected override string RecruitText => "\"I'm yours for a while. Point me at something.\"";

    protected override bool IsTraveller => false;
    protected override int ContractWaves => WavesForCost(HireCost);
    protected override int CostCoins => HireCost;
    protected override ID DefensiveWeapon => ID.CrudeHatchet;

    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.CharSprite = ID.Raider;
        return info;
    }

    protected override void OnRecruited()
    {
        base.OnRecruited();
        Tent?.Consume();
    }
}
