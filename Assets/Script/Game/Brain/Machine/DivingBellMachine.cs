using UnityEngine;

[System.Serializable]
public class DivingBellInfo : StructureInfo
{
    private const float WarningHealthFraction = 0.2f;

    [System.NonSerialized] private bool _exploded;

    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
    }

    public override void OnHit(MobInfo info)
    {
        if (Health > MaxHealth * WarningHealthFraction) return;
        BarkModule.Alarm("The bell is giving out!");
    }

    public override bool AbsorbLethalDamage(MobInfo info)
    {
        if (!_exploded)
        {
            _exploded = true;
            if (Machine is DivingBellMachine machine) machine.Burst();
            Dive.CriticalFailure();
        }
        return true;
    }
}

public class DivingBellMachine : BellMachine, IActionSecondaryInteract
{
    private const float CheckInterval = 0.5f;
    private const int BurstDamage = 200;
    private const float BurstRadius = 5f;
    private const float BurstShakeSpeed = 90f;
    private const float BurstShakeStrength = 0.9f;
    private const float BurstShakeDuration = 0.9f;
    private const int BurstFireCount = 6;

    private static readonly ExplosionProjectileInfo BurstBang = new ExplosionProjectileInfo
    {
        Damage = BurstDamage,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        Radius = BurstRadius,
        EnvironmentOnly = true,
        AffectsStructures = true,
        AffectsBells = false,
        BreaksBlocks = false,
        Ignites = true,
        ShakeSpeed = BurstShakeSpeed,
        ShakeStrength = BurstShakeStrength,
        ShakeDuration = BurstShakeDuration,
    };

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(164, 164, 196);

    private readonly MobInfo _burstSource = CreateProjectileSource(HitboxType.All);

    private DivingBellInfo BellInfo => (DivingBellInfo)Info;
    private float _checkTimer;

    public static Info CreateInfo()
    {
        int health = Save.BellHealthFor(Save.Inst?.BellArmor ?? 0);
        return new DivingBellInfo
        {
            Health = health,
            MaxHealth = health,
            Loot = ID.Null,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            SpawnsRubble = false,
            GlowOn = true,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        Dive.Bell = BellInfo;
        _checkTimer = 0f;
    }

    public void OnActionSecondary(Info info)
    {
        if (!Main.InGameplay) return;
        FloatingText.Say(Info, "*click*");
        SwingFromInteraction();

        if (GUIMain.GUIMenu.TerminalShowing)
        {
            GUIMain.GUIMenu.Show(false);
            return;
        }
        if (!World.IsHub && (Dive.Resolved || !Dive.CanLeave)) return;
        if (GUIMain.GUIMenu.Showing) return;
        Audio.PlaySFX(SfxID.Text, transform.position);
        GUIMain.GUIMenu.OpenTerminal();
    }

    public void Burst()
    {
        Vector3 origin = transform.position + Vector3.up * 0.4f;
        Projectile.Spawn(origin, origin + Vector3.forward, BurstBang, HitboxType.All, _burstSource);
        for (int i = 0; i < BurstFireCount; i++)
        {
            Vector2 offset = Random.insideUnitCircle * BurstRadius * 0.5f;
            Particle.Create(origin + new Vector3(offset.x, Random.Range(0f, 1.5f), offset.y), Particles.Fire, false);
        }
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost() || Dive.Resolved) return;

        _checkTimer += Time.deltaTime;
        if (_checkTimer < CheckInterval) return;
        _checkTimer = 0f;

        bool partyDown = Save.Inst == null || !Save.Inst.players.Exists(p => !p.IsDelver && !p.Destroyed && p.Health > 0);
        if (partyDown) Dive.Fail();
    }
}
