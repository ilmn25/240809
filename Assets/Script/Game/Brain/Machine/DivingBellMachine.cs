using System.Collections.Generic;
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
        int health = DiveMeta.BellHealthFor(DiveMeta.Inst?.BellArmor ?? 0);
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

        if (World.IsHub)
        {
            if (!GUIMain.GUIMenu.Showing) GUIMain.GUIMenu.OpenHub();
            return;
        }

        if (Dive.Resolved || !Dive.CanLeave)
        {
            BarkModule.Notify("Not while the dark is out. Surface by day.", BarkModule.WarnColor);
            return;
        }

        var next = new Dictionary<string, Dialogue>
        {
            { "Surface", new Dialogue { OnOpen = Surface } },
        };
        if (!CollectionBell.HasBell)
            next["Call Extract"] = new Dialogue { OnOpen = CallExtract };
        next["Back"] = new Dialogue { OnOpen = CloseDialogue };

        Dialogue.Target = new Dialogue
        {
            Text = CollectionBell.HasBell
                ? $"Extraction bell out. {Trade.Format(Dive.Cargo)} in its hold."
                : "The dive terminal. Call an extraction bell to send cargo up.",
            Next = next,
        };
        Dialogue.Source = null;
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }

    private static void CallExtract()
    {
        Dialogue.Show(false);
        CollectionBell.CallExtract();
    }

    private static void Surface()
    {
        Dialogue.Show(false);
        Dive.Leave();
    }

    private static void CloseDialogue() => Dialogue.Show(false);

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
