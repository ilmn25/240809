using System.Collections.Generic;
using UnityEngine;

public class GuideMachine : PassiveNPCMachine, IActionSecondaryInteract
{
    public const int FlowerCost = 2;
    public const float CompanionDuration = 45f;

    /// <summary>Every meadow flower the Guide asks for, two of each.</summary>
    private static readonly ID[] FlowerTypes = { ID.Orchids, ID.Tulips, ID.Daisies };

    private static readonly (ID[] AnyOf, string Tip)[] GearTips =
    {
        (new[] { ID.WoodenShield, ID.SteelShield },
            "\"You carry no shield. Craft one — it blocks hits before they reach you.\""),
        (new[] { ID.Spear, ID.SteelSword, ID.Rapier, ID.Dagger },
            "\"You carry no weapon. A spear keeps the beasts at arm's length.\""),
        (new[] { ID.CrudeHatchet, ID.LeadHatchet, ID.SteelAxe, ID.DiamondAxe },
            "\"No hatchet? You will need one to chop fallen logs.\""),
        (new[] { ID.CrudePickaxe, ID.LeadPickaxe, ID.SteelPickaxe },
            "\"No pickaxe? You will need one to break stone.\""),
        (new[] { ID.Torch },
            "\"Take a torch. Night in the Abyss is dark, and worse things wake in it.\""),
    };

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

        List<Storage> sources = ItemRecipe.Sources();
        List<ID> missing = MissingFlowers(sources);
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

        options["Ask for advice"] = CreateGuideDialogue(sources);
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
    private static Dialogue CreateGuideDialogue(List<Storage> sources)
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

        List<string> tips = new List<string>
        {
            "Are you also a delver?, welcome to the Abyss!",
            "The Abyss is a dangerous place.",
            "You can craft items using the resources you find.",
            "You can also build structures to protect yourself.",
        };

        foreach (var gear in GearTips)
            if (IsMissing(sources, gear.AnyOf))
                tips.Add(gear.Tip);

        tips.Add("Good luck!");

        Dialogue dialogue = null;
        for (int i = tips.Count - 1; i >= 0; i--)
            dialogue = tip(tips[i], dialogue);
        return dialogue;
    }

    private static bool IsMissing(List<Storage> sources, ID[] anyOf)
    {
        foreach (ID id in anyOf)
            if (ItemRecipe.AmountIn(sources, id) > 0) return false;
        return true;
    }
}
