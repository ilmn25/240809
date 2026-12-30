using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class OwlStatueInfo : StructureInfo
{
    public override bool IsWorkJob => false;
    public bool UpgradeClaimed;
}

public class OwlStatueMachine : SpawnerStructureMachine, IActionSecondaryInteract
{
    protected override int RespawnDelayDays => 3;

    private const float GuideLeash = 8f;
    private const int FlowerCost = 10;
    private static readonly ID[] FlowerTypes = { ID.Orchids, ID.Tulips, ID.Daisies };

    public static Info CreateInfo()
    {
        return new OwlStatueInfo
        {
            Health = 100,
            Loot = ID.OwlStatue,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            GlowOn = true,
        };
    }

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(164, 164, 196);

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

        Dialogue root = new Dialogue
        {
            Text = "The owl's eyes gleam. Offer flowers, and receive a single blessing.",
            Next = new Dictionary<string, Dialogue>(),
        };

        if (!statue.UpgradeClaimed)
        {
            List<Storage> sources = ItemRecipe.Sources();
            int shortfall = FlowerShortfall(sources);
            string cost = Trade.Colored(
                shortfall == 0 ? $"Offer flowers ({FlowerCost} flowers)" : $"Offer flowers ({FlowerCost} flowers, {shortfall} short)",
                shortfall == 0);
            if (shortfall == 0)
            {
                UpgradeId choice = Upgrades.RandomUpgrade();
                root.Next[cost] = new Dialogue
                {
                    Text = Upgrades.FoundText(choice),
                    OnOpen = () => Offer(player, statue, sources, choice),
                };
            }
            else
            {
                root.Next[cost] = new Dialogue
                {
                    Text = $"The owl clicks its beak. It needs {FlowerCost} flowers of any kind — {shortfall} more to go.",
                };
            }
        }

        Dialogue.Target = root;
        Dialogue.Source = null;
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }

    private static void Offer(PlayerInfo player, OwlStatueInfo statue, List<Storage> sources, UpgradeId upgrade)
    {
        if (player == null || statue.UpgradeClaimed || FlowerShortfall(sources) > 0) return;

        int left = FlowerCost;
        foreach (ID flower in FlowerTypes)
        {
            int take = Mathf.Min(left, ItemRecipe.AmountIn(sources, flower));
            if (take > 0) ItemRecipe.RemoveFrom(sources, flower, take);
            left -= take;
        }

        statue.UpgradeClaimed = true;
        if (Helper.IsHost()) UpgradeSync.Grant(player, upgrade);
        else UpgradeSync.RequestUpgrade(player.uid, upgrade);
    }

    private static int FlowerShortfall(List<Storage> sources)
    {
        int total = 0;
        foreach (ID flower in FlowerTypes)
            total += ItemRecipe.AmountIn(sources, flower);
        return Mathf.Max(0, FlowerCost - total);
    }
}
