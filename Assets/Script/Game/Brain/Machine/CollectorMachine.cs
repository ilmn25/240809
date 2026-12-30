/// <summary>A travelling trader who melts scrap down into credit: right-click it to open
/// what it buys and click a piece to sell it.</summary>
public class CollectorMachine : TraderNPCMachine
{
    public override TradeMode Mode => TradeMode.Sell;
    protected override ID MenuId => ID.Collector;
    protected override string Greeting => "Got any scrap to sell?";

    public static Info CreateInfo() => PassiveInfo.CreateNpc();
}
