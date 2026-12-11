using UnityEngine;

public class PilgrimMachine : ContractableNPCMachine
{
    public const int HireCost = 3 * Trade.CopperPerSilver;

    public override string Announce => "A wandering pilgrim is hailing me, offering an escort...";
    protected override string Greeting => "\"Roads are bad tonight. My axe is yours for a fair price.\"";
    protected override string Backstory => "\"I've walked every road in the abyss. Mostly it's walking that kills you.\"";
    protected override string RecruitText => "\"A short contract, nothing more. Then I move on.\"";

    protected override int ContractWaves => WavesForCost(HireCost);
    protected override int CostCoins => HireCost;

    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.CharSprite = ID.Nomad;
        return info;
    }
}
