using UnityEngine;

/// <summary>A friendly nomad of the travelling bandwagon. Each nomad opens the
/// bandwagon's shop, which sells goods for specific resources. When spawned by a
/// caravan the nomad follows the wagon and leaves with it (see
/// GroundMobMachine.UpdateCaravanFollow).</summary>
public class NomadMachine : TraderNPCMachine
{
    public override TradeMode Mode => TradeMode.Shop;
    protected override ID MenuId => ID.Nomad;
    protected override string Greeting => "The road is long. Take a look at what we've gathered.";

    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.DistAttack = 2;
        info.DistDisengage = 40;
        info.CharSprite = ID.Nomad;
        return info;
    }
}
