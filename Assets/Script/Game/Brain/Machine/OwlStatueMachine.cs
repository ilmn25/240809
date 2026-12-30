using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class OwlStatueInfo : StructureInfo
{
    public override bool IsWorkJob => false;
    public int BlessingCount;
}

public class OwlStatueMachine : SpawnerStructureMachine, IActionSecondaryInteract
{
    protected override int RespawnDelayDays => 3;

    private const float GuideLeash = 8f;
    private const int BaseFlowerCost = 10;
    private static readonly ID[] FlowerTypes = { ID.Orchids, ID.Tulips, ID.Daisies };

    public static Info CreateInfo()
    {
        return new OwlStatueInfo
        {
            Health = 100,
            Loot = ID.OwlStatue,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
        };
    }

    /// <summary>Spawns a new guide in the statue's own cell; it stays leashed to the statue.</summary>
    protected override Info SpawnUnit(int index)
    {
        Info guideInfo = Entity.Spawn(ID.Guide, Vector3Int.FloorToInt(transform.position));
        if (guideInfo != null)
        {
            if (guideInfo.Machine is GuideMachine guide) guide.Home = (StructureInfo)Info;
            GuardModule.Attach(guideInfo, transform.position, GuideLeash);
        }
        return guideInfo;
    }

    public void OnActionSecondary(Info info)
    {
        if (Main.PlayerInfo == null) return;
        PlayerInfo player = Main.PlayerInfo;
        OwlStatueInfo statue = (OwlStatueInfo)Info;

        int blessings = statue.BlessingCount + 1;
        int flowerCost = BaseFlowerCost * blessings;

        Dialogue root = new Dialogue
        {
            Text = "The owl's eyes gleam. Each offering asks for more flowers and grants a greater blessing.",
            Next = new Dictionary<string, Dialogue>(),
        };

        List<Storage> sources = ItemRecipe.Sources();
        int shortfall = FlowerShortfall(sources, flowerCost);
        string cost = Trade.Colored(
            shortfall == 0
                ? $"Offer flowers ({flowerCost} flowers for {BlessingsText(blessings)})"
                : $"Offer flowers ({flowerCost} flowers, {shortfall} short)",
            shortfall == 0);
        if (shortfall == 0)
        {
            UpgradeId[] rewards = RollRewards(blessings);
            root.Next[cost] = new Dialogue
            {
                Text = RewardText(rewards),
                OnOpen = () => Offer(player, statue, sources, flowerCost, rewards),
            };
        }
        else
        {
            root.Next[cost] = new Dialogue
            {
                Text = $"The owl clicks its beak. It needs {flowerCost} flowers of any kind — {shortfall} more to go.",
            };
        }

        Dialogue.Target = root;
        Dialogue.Source = null;
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }

    private static string BlessingsText(int count) => count == 1 ? "1 blessing" : $"{count} blessings";

    private static UpgradeId[] RollRewards(int count)
    {
        UpgradeId[] rewards = new UpgradeId[count];
        for (int i = 0; i < count; i++) rewards[i] = Upgrades.RandomUpgrade();
        return rewards;
    }

    private static string RewardText(UpgradeId[] rewards)
    {
        string text = "";
        foreach (UpgradeId reward in rewards)
        {
            if (text.Length > 0) text += " ";
            text += Upgrades.FoundText(reward);
        }
        return text;
    }

    private static void Offer(PlayerInfo player, OwlStatueInfo statue, List<Storage> sources, int flowerCost, UpgradeId[] rewards)
    {
        if (player == null || FlowerShortfall(sources, flowerCost) > 0) return;

        int left = flowerCost;
        foreach (ID flower in FlowerTypes)
        {
            int take = Mathf.Min(left, ItemRecipe.AmountIn(sources, flower));
            if (take > 0) ItemRecipe.RemoveFrom(sources, flower, take);
            left -= take;
        }

        foreach (UpgradeId reward in rewards)
        {
            if (Helper.IsHost()) UpgradeSync.Grant(player, reward);
            else UpgradeSync.RequestUpgrade(player.uid, reward);
        }
        statue.BlessingCount++;
    }

    private static int FlowerShortfall(List<Storage> sources, int flowerCost)
    {
        int total = 0;
        foreach (ID flower in FlowerTypes)
            total += ItemRecipe.AmountIn(sources, flower);
        return Mathf.Max(0, flowerCost - total);
    }
}
