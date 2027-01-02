using UnityEngine;

[System.Serializable]
public class DivingBellInfo : StructureInfo
{
    private const float WarningHealthFraction = 0.35f;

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
        FloatingText.Say(this, "THE BELL IS GIVING OUT!", BarkModule.SiegeWarnColor);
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
        FireCount = BurstFireCount,
        FireScatter = BurstRadius * 0.5f,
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
        SwingFromInteraction();
        if (Scene.Busy || BroadcastBell.QuotaDeadlineActive)
        {
            FloatingText.Say(Info, "Terminal locked for the quota audit.");
            return;
        }
        if (World.IsHub && Save.Inst != null && Save.Inst.QuotaDeadlineUnmet)
        {
            FloatingText.Say(Info, "*click*");
            if (BroadcastBell.ShowQuotaDeadline())
                BarkModule.Warn("Quota's short. The company's calling.");
            return;
        }
        if (GUIMain.GUIMenu.TerminalShowing)
        {
            FloatingText.Say(Info, "*click*");
            GUIMain.GUIMenu.Show(false);
            return;
        }
        if (GUIMain.GUIMenu.Showing || (!World.IsHub && (Dive.Resolved || !Dive.CanLeave)))
        {
            FloatingText.Say(Info, "*click*");
            return;
        }
        Destination destination = Save.Inst.Destination;
        FloatingText.Say(Info, $"Destination: {destination.Name}. Weather: {destination.CurrentWeather}.");
        Audio.PlaySFX(SfxID.Text, transform.position);
        GUIMain.GUIMenu.OpenTerminal();
    }

    public void Burst()
    {
        Vector3 origin = transform.position + Vector3.up * 0.4f;
        Projectile.Spawn(origin, origin + Vector3.forward, BurstBang, HitboxType.All, _burstSource);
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
