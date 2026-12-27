using UnityEngine;

public class FlowerMimicMachine : GroundMobMachine
{
    private const float DisguiseScale = 1.16f;

    private readonly ProjectileInfo _bite = new ContactDamageProjectileInfo
    {
        Damage = 3,
        Knockback = 9,
        CritChance = 5,
        Radius = 0.6f,
    };

    private FlowerMimicInfo Mimic => (FlowerMimicInfo)Info;

    public static Info CreateInfo()
    {
        return new FlowerMimicInfo()
        {
            HealthMax = 12,
            DistAttack = 2,
            DistAlert = 12,
            DistDisengage = 20,
            DistRoam = 2,
            SpeedGround = 5,
            SpeedAir = 6,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnStart()
    {
        ApplyDisguise();
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackSwing(_bite));
        AddState(new EquipSelectState());
    }

    private void ApplyDisguise()
    {
        int hash = 0;
        foreach (char c in Info.uid) hash = hash * 31 + c;
        Info.CharSprite = Mathf.Abs(hash % 3) switch
        {
            0 => ID.Orchids,
            1 => ID.Tulips,
            _ => ID.Daisies,
        };
        Info.SpriteCharRenderer.sprite = Cache.LoadSprite("Sprite/" + Info.CharSprite);
        Info.Sprite.localScale = Vector3.one * DisguiseScale;
    }

    public override void OnUpdate()
    {
        if (!Mimic.Revealed || !IsCurrentState<DefaultState>()) return;

        UpdateAggro();
        if (!EngageTarget()) SetState<MobIdle>();
    }
}
