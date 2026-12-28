/// <summary>A resident money changer: right-click it to open the exchange and click a coin
/// to trade up a tier, forty copper for a silver and forty silver for a gold.</summary>
public class ExchangerMachine : TraderNPCMachine
{
    private const float HomeLeash = 8f;

    public override TradeMode Mode => TradeMode.Craft;
    protected override ID MenuId => ID.Exchanger;
    protected override string Greeting => "Looking to exchange money?";
    protected override bool LeavesAtDusk => false;
    protected override bool Wanders => true;

    public static Info CreateInfo() => PassiveInfo.CreateNpc<ExchangerInfo>();

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobRoam());
        GuardModule.Attach(this, transform.position, HomeLeash);
    }
}

[System.Serializable]
public class ExchangerInfo : PassiveInfo
{
    public override void Destroy()
    {
        if (!Destroyed && Helper.IsHost())
            ExchangerResidency.OnDied();
        base.Destroy();
    }
}
