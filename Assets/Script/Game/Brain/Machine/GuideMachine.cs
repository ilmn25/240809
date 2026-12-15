using System.Collections.Generic;
using UnityEngine;

public class GuideMachine : ContractableNPCMachine
{
    public const int FlowerCost = 10;

    public StructureInfo Home;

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

    public override string Announce => "The Guide is waiting by the owl statue...";
    protected override string Greeting => "\"Need a hand?\"";
    protected override string Backstory => "\"I have walked this abyss longer than most.\"";
    protected override string RecruitText => "\"I'll walk with you a while.\"";

    protected override bool IsTraveller => false;
    protected override int ContractWaves => 15;
    protected override ID DefensiveWeapon => ID.CrudeHatchet;

    public static Info CreateInfo() => PassiveInfo.CreateNpc();

    protected override void ShowMenu(PlayerInfo payer)
    {
        Sprite portrait = Cache.LoadSprite("Sprite/Guide");
        Dictionary<string, Dialogue> options = new Dictionary<string, Dialogue>();

        List<Storage> sources = ItemRecipe.Sources();
        int shortfall = FlowerShortfall(sources);
        string cost = Trade.Colored(
            shortfall == 0 ? $"Recruit for {FlowerCost} flowers" : $"Recruit ({FlowerCost} flowers, {shortfall} short)",
            shortfall == 0);
        if (shortfall == 0)
        {
            options[cost] = new Dialogue
            {
                Text = $"\"I'll walk with you a while.\" The Guide takes the flowers and joins you for {ContractWaves} waves.",
                Sprite = portrait,
                OnOpen = CompleteRecruit,
            };
        }
        else
        {
            options[cost] = new Dialogue
            {
                Text = $"\"I need {FlowerCost} flowers of any kind — {shortfall} more to go.\"",
                Sprite = portrait,
            };
        }

        options["Ask for advice"] = CreateGuideDialogue(sources);
        options["Leave"] = new Dialogue { Text = "\"Stay safe out there.\"" };

        ShowDialogue(new Dialogue
        {
            Text = $"\"Need a hand? {FlowerCost} flowers of any kind buys you a short escort.\"",
            Sprite = portrait,
            Next = options,
        });
    }

    private void CompleteRecruit()
    {
        List<Storage> sources = ItemRecipe.Sources();
        if (FlowerShortfall(sources) > 0) return;

        int left = FlowerCost;
        foreach (ID flower in FlowerTypes)
        {
            int take = Mathf.Min(left, ItemRecipe.AmountIn(sources, flower));
            if (take > 0) ItemRecipe.RemoveFrom(sources, flower, take);
            left -= take;
        }

        HireCompanion();
        if (Home != null) Home.Spent = true;
        Depart();
    }

    private static int FlowerShortfall(List<Storage> sources)
    {
        int total = 0;
        foreach (ID flower in FlowerTypes)
            total += ItemRecipe.AmountIn(sources, flower);
        return Mathf.Max(0, FlowerCost - total);
    }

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
