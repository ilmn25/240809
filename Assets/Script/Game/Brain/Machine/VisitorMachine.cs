using System.Collections.Generic;

public class VisitorMachine : GroundMobMachine
{
    private static readonly ProjectileInfo ClawProjectile = new ContactDamageProjectileInfo {
        Damage = 16,          // very strong — kills most players in a couple hits
        Knockback = 16,
        CritChance = 20,
        Radius = 1.0f,
    };

    private VisitorInfo Visitor => (VisitorInfo)Info;

    public static Info CreateInfo()
    {
        PlayerInfo mimic = MimicTarget();
        return new VisitorInfo()
        {
            Mimic = mimic,
            HealthMax = mimic?.HealthMax ?? 16,
            CharSprite = mimic?.CharSprite ?? ID.Chito,
            SpeedGround = 8,
            SpeedAir = 10,
            DistAttack = 2,
            DistFollow = 4,
            DistAlert = 12,
            DistDisengage = 40,
            DistRoam = 6,
        };
    }

    private static PlayerInfo MimicTarget()
    {
        List<PlayerInfo> players = Save.Inst?.players;
        return players is { Count: > 0 } ? players[0] : null;
    }

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobChaseAction());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackSwing(ClawProjectile));
        AddState(new MobAttackThrust());
        AddState(new MobAttackShoot());
        AddState(new MobAttackThrow());
        AddState(new MobEscape());
        AddState(new EquipSelectState());

        PlayerInfo mimic = Visitor.Mimic;
        ItemSlot tool = (mimic?.Equipment) is { Stack: > 0 } held ? held : mimic?.Storage?.GetSelected();
        if (tool is { Stack: > 0 }) Info.SetEquipment(new ItemSlot(tool.ID));
    }

    public override void OnUpdate()
    {
        UpdateAggro();
        if (!IsCurrentState<DefaultState>()) return;
        if (!EngageTarget()) RoamOrIdle();
    }
}
