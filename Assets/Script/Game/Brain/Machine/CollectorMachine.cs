using UnityEngine;

/// <summary>A travelling trader who melts scrap down into coin: right-click it to open
/// what it buys and click a piece to sell it.</summary>
public class CollectorMachine : TraderNPCMachine
{
    public override TradeMode Mode => TradeMode.Sell;
    protected override ID MenuId => ID.Collector;
    protected override string Greeting => "Got any scrap to sell?";
    protected override Sprite Portrait => Cache.LoadSprite("Sprite/Collector");

    public static Info CreateInfo() => PassiveInfo.CreateNpc();
}
