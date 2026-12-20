public abstract class TraderNPCMachine : NPCMachine, IActionSecondaryInteract, ITrader, IHoverText
{
    public CraftInfo Menu { get; private set; }

    protected override bool LeavesAtDusk => true;

    public abstract TradeMode Mode { get; }

    protected abstract ID MenuId { get; }
    protected abstract string Greeting { get; }
    public string HoverText => Greeting;

    public override void OnStart()
    {
        base.OnStart();

        Menu = new CraftInfo { id = MenuId };
        AddState(new TradeState());
    }

    public virtual void OnActionSecondary(Info info)
    {
        BeginInteraction();
        Info.HasTalked = true;
        ToggleStation<TradeState>();
    }
}
