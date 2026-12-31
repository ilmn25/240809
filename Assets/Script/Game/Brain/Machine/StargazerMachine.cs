using System.Collections.Generic;

public class StargazerMachine : TravellerNPCMachine
{
    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.CharSprite = ID.Stargazer;
        return info;
    }

    public override string Announce => "A stargazer is setting up a brass scope in the grass...";
    protected override string Greeting => "\"The sky is a lie at this hour. The moons, though — the moons are honest.\"";
    protected override EncounterDirector.Kind EncounterKind => EncounterDirector.Kind.Petitioner;

    protected override void Interact(PlayerInfo payer)
    {
        Dictionary<string, Dialogue> options = new Dictionary<string, Dialogue>();
        if (DiveMeta.Inst != null && DiveMeta.Inst.Has(MoonUnlock.Stargazer))
        {
            options["Ask about the far moons"] = Line("\"You already carry the light of Lantern Reef. Keep it dry.\"");
        }
        else
        {
            options["Ask about the far moons"] = new Dialogue
            {
                Text = "\"Longest night, lowest tide. A reef rises where no chart says it should — a lantern in the black.\"\n\nThe stargazer presses a folded chart into your hand.",
                Sprite = Portrait,
                OnOpen = Reveal,
            };
        }
        options["Leave"] = Line("\"Mind the dark.\"");

        ShowRoot(options);
    }

    private void Reveal()
    {
        if (DiveMeta.Inst == null) return;
        DiveMeta.Inst.Unlock(MoonUnlock.Stargazer);
        Audio.PlaySFX(SfxID.Notification, transform.position);
    }
}
