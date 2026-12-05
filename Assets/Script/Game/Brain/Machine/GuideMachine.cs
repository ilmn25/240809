using System.Collections.Generic;
using UnityEngine;

public class GuideMachine : PassiveNPCMachine, IActionSecondaryInteract
{
    public const int FlowerCost = 2;
    public const float CompanionDuration = 45f;

    /// <summary>Every meadow flower the Guide asks for, two of each.</summary>
    private static readonly ID[] FlowerTypes = { ID.Orchids, ID.Tulips, ID.Daisies };

    public static Info CreateInfo() => PassiveInfo.CreateNpc();

    protected override ID DefensiveWeapon => ID.CrudeHatchet;

    public void OnActionSecondary(Info info)
    {
        BeginInteraction();

        ShowMenu(info as PlayerInfo ?? Main.PlayerInfo);
    }

    /// <summary>The flower types the payer is short of, FlowerCost being the mark.</summary>
    private static List<ID> MissingFlowers(List<Storage> sources)
    {
        List<ID> missing = new List<ID>();
        foreach (ID flower in FlowerTypes)
            if (ItemRecipe.AmountIn(sources, flower) < FlowerCost)
                missing.Add(flower);
        return missing;
    }

    /// <summary>Offers to hire the Guide like the mercenary, or to hear his tips.</summary>
    private void ShowMenu(PlayerInfo payer)
    {
        Sprite portrait = Cache.LoadSprite("Sprite/Guide");
        Dictionary<string, Dialogue> options = new Dictionary<string, Dialogue>();

        List<ID> missing = MissingFlowers(ItemRecipe.Sources());
        if (missing.Count == 0)
        {
            options[$"Recruit for {FlowerCost} of each flower"] = new Dialogue
            {
                Text = $"\"I'll walk with you a while.\" The Guide takes the flowers and joins you for {CompanionDuration:0} seconds.",
                Sprite = portrait,
                OnOpen = CompleteRecruit,
            };
        }
        else
        {
            options["Recruit"] = new Dialogue
            {
                Text = $"\"I need {FlowerCost} of each flower — still missing {string.Join(", ", missing)}.\"",
                Sprite = portrait,
            };
        }

        options["Ask for advice"] = CreateGuideDialogue();
        options["Leave"] = new Dialogue { Text = "\"Stay safe out there.\"" };

        ShowDialogue(new Dialogue
        {
            Text = $"\"Need a hand? {FlowerCost} of each flower buys you a short escort.\"",
            Sprite = portrait,
            Next = options,
        });
    }

    /// <summary>Pays the flowers and spawns a temporary Guide companion, like a hired mercenary.</summary>
    private void CompleteRecruit()
    {
        List<Storage> sources = ItemRecipe.Sources();
        if (MissingFlowers(sources).Count > 0) return;

        foreach (ID flower in FlowerTypes)
            ItemRecipe.RemoveFrom(sources, flower, FlowerCost);

        SpawnCompanion(ID.Guide, CompanionDuration);

        Info.Destroy();
        Unload();
    }

    // Steps the player through the early-game progression. Pressing the interact
    // key again advances to the next tip.
    private static Dialogue CreateGuideDialogue()
    {
        Dialogue tip(string text, Dialogue next = null)
        {
            return new Dialogue
            {
                Text = text,
                Sprite = Cache.LoadSprite("Sprite/Guide"),
                Next = next == null ? null : new Dictionary<string, Dialogue> { [""] = next },
            };
        }

        return tip("Are you also a delver?, welcome to the Abyss!",
            tip("The Abyss is a dangerous place.",
                tip("You can craft items using the resources you find.",
                    tip("You can also build structures to protect yourself.",
                        tip("Good luck!")))));
    }
}
