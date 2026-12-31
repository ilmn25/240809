using UnityEngine;

[System.Serializable]
public class DivingBellInfo : StructureInfo
{
    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
    }

    public override void OnDestroy(MobInfo info) => Dive.Fail();
}

public class DivingBellMachine : BellMachine, IActionSecondaryInteract
{
    private const float CheckInterval = 0.5f;

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(164, 164, 196);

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

        if (!World.IsHub && (Dive.Resolved || !Dive.CanLeave))
        {
            BarkModule.Notify("Not during a raid. Wait for the break.", BarkModule.WarnColor);
            return;
        }
        if (GUIMain.GUIMenu.Showing) return;
        Audio.PlaySFX(SfxID.Text, transform.position);
        GUIMain.GUIMenu.OpenTerminal();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost() || Dive.Resolved) return;

        _checkTimer += Time.deltaTime;
        if (_checkTimer < CheckInterval) return;
        _checkTimer = 0f;

        bool partyDown = Save.Inst == null || !Save.Inst.players.Exists(p => !p.IsDelver && !p.Destroyed && p.Health > 0);
        bool bellDead = BellInfo.Health <= 0f;
        if (partyDown || bellDead) Dive.Fail();
    }
}
