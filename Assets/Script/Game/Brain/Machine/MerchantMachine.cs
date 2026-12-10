/// <summary>A travelling merchant that lives at the Old Radio. It flees from
/// attackers (fighting back when cornered); interact with it to open its shop
/// (the craft UI with a fixed inventory of goods).</summary>
public class MerchantMachine : TraderNPCMachine
{
    protected override bool LeavesAtDusk => false;

    public override TradeMode Mode => TradeMode.Shop;
    protected override ID MenuId => ID.Merchant;
    protected override string Greeting => "I've been tracking this signal for ages...";

    public static Info CreateInfo() => PassiveInfo.CreateNpc();

    public override void OnActionSecondary(Info info)
    {
        Menu.RefreshDaily();
        base.OnActionSecondary(info);
    }
}
