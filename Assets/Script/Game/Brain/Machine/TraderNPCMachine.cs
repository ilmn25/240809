using UnityEngine;

public abstract class TraderNPCMachine : NPCMachine, IActionSecondaryInteract, ITrader
{
    public CraftInfo Menu { get; private set; }

    protected override bool LeavesAtDusk => true;

    public abstract TradeMode Mode { get; }

    protected abstract ID MenuId { get; }
    protected abstract string Greeting { get; }
    protected virtual Sprite Portrait => null;

    public override void OnStart()
    {
        base.OnStart();

        Menu = new CraftInfo { id = MenuId };
        AddState(new TradeState());
    }

    public virtual void OnActionSecondary(Info info)
    {
        BeginInteraction();
        ToggleStation<TradeState>(Greeting, Portrait);
    }
}
