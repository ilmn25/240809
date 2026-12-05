using UnityEngine;

/// <summary>A travelling money changer of the bandwagon: right-click it to open the exchange
/// and click a coin to trade up a tier, forty copper for a silver and forty silver for a
/// gold.</summary>
public class ExchangerMachine : TraderNPCMachine
{
    public override TradeMode Mode => TradeMode.Craft;
    protected override ID MenuId => ID.Exchanger;
    protected override string Greeting => "Looking to exchange money?";
    protected override Sprite Portrait => Cache.LoadSprite("Sprite/Exchanger");

    public static Info CreateInfo() => PassiveInfo.CreateNpc();
}
