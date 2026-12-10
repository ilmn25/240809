using System.Collections.Generic;
using UnityEngine;

public abstract class TravellerNPCMachine : NPCMachine, IActionSecondaryInteract, IEncounterAnnounce
{
    public abstract string Announce { get; }
    protected abstract string Greeting { get; }
    protected abstract EncounterDirector.Kind EncounterKind { get; }
    protected virtual bool IsTraveller => true;

    protected Sprite Portrait => Cache.LoadSprite("Sprite/" + Info.CharSprite);

    protected override bool ShouldLeave()
    {
        if (!IsTraveller) return false;
        PlayerInfo player = Main.PlayerInfo;
        return player == null || player.Destroyed ||
               Helper.SquaredDistance(player.position, transform.position) >
               LeaveDistance * LeaveDistance ||
               Environment.IsDusk;
    }

    public virtual void OnActionSecondary(Info info)
    {
        BeginInteraction();
        ShowMenu(info as PlayerInfo ?? Main.PlayerInfo);
    }

    protected abstract void ShowMenu(PlayerInfo payer);

    protected void ShowRoot(Dictionary<string, Dialogue> options)
    {
        ShowDialogue(new Dialogue { Text = Greeting, Sprite = Portrait, Next = options });
    }

    protected Dialogue Line(string text) => new Dialogue { Text = text, Sprite = Portrait };

    protected override void Depart()
    {
        if (IsTraveller) EncounterDirector.MarkLeft(EncounterKind);
        base.Depart();
    }
}
