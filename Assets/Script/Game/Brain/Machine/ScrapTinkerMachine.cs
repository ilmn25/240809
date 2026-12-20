/// <summary>A wandering tinkerer who pays coin for scrap metal.</summary>
public class ScrapTinkerMachine : RequestNPCMachine
{
    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        return info;
    }

    public override string Announce => "A tinkerer is rattling up with a cart of junk...";
    protected override string Greeting =>
        $"\"Scrap metal? I'll pay {Trade.PlainFormat(RewardCoins)} for {RequestAmount} {Helper.ToDisplayName(RequestItem)}.\"";
    protected override string Thanks => $"\"Pleasure doing business. Here's {Trade.PlainFormat(RewardCoins)}.\"";
    protected override ID RequestItem => ID.IronChunks;
    protected override int RequestAmount => 3;
    protected override int RewardCoins => 30;
}
