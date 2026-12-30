using System;
using System.Collections.Generic;

[Serializable]
public class TerminalInfo : StructureInfo
{
    public override bool IsWorkJob => false;
}

public class TerminalMachine : StructureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo() => new TerminalInfo
    {
        Health = 500,
        MaxHealth = 500,
        Loot = ID.Null,
        SfxHit = SfxID.HitMetal,
        SfxDestroy = SfxID.HitMetal,
        threshold = 99,
        operationType = OperationType.None,
        SpawnsRubble = false,
        GlowOn = true,
    };

    public void OnActionSecondary(Info info)
    {
        if (!Main.InGameplay) return;

        if (World.IsHub)
        {
            SwingFromInteraction();
            if (!GUIMain.GUIMenu.Showing) GUIMain.GUIMenu.OpenHub();
            return;
        }

        if (Dive.Resolved || !Dive.CanLeave)
        {
            BarkModule.Notify("Not while the dark is out. Surface by day.", BarkModule.WarnColor);
            return;
        }

        Dialogue.Target = new Dialogue
        {
            Text = $"Surface the bell with {Trade.Format(Dive.Cargo)} in cargo?",
            Next = new Dictionary<string, Dialogue>
            {
                { "Surface", new Dialogue { OnOpen = Surface } },
                { "Back", new Dialogue { OnOpen = CloseDialogue } },
            },
        };
        Dialogue.Source = null;
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
        SwingFromInteraction();
    }

    private static void Surface()
    {
        CloseDialogue();
        Dive.Leave();
    }

    private static void CloseDialogue() => Dialogue.Show(false);
}
