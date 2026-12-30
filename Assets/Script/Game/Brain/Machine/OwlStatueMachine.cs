using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class OwlStatueInfo : StructureInfo
{
    public override bool IsWorkJob => false;
}

public class OwlStatueMachine : SpawnerStructureMachine, IActionSecondaryInteract
{
    protected override int RespawnDelayDays => 3;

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

    private const float GuideLeash = 8f;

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

    private const int OfferCount = 3;

    public void OnActionSecondary(Info info)
    {
        if (Main.PlayerInfo == null) return;
        Dialogue.Target = BuildUpgradeDialogue(Info.uid, Main.PlayerInfo);
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }

    private static Dialogue BuildUpgradeDialogue(string statueUid, PlayerInfo player)
    {
        Dialogue root = new Dialogue
        {
            Text = "Offer coin for strength.",
            Next = new Dictionary<string, Dialogue>(),
        };

        foreach (UpgradeId upgrade in Upgrades.RollOffers(statueUid, OfferCount, player))
        {
            UpgradeId choice = upgrade;
            root.Next[Upgrades.OfferLabel(player, choice)] = new Dialogue
            {
                Text = OfferResult(player, choice),
                OnOpen = () => Buy(player, choice),
            };
        }
        return root;
    }

    private static string OfferResult(PlayerInfo player, UpgradeId upgrade)
    {
        if (Upgrades.IsMaxed(player, upgrade)) return "The statue is silent. You already carry all it can give.";
        if (!Trade.CanAfford(ID.Null, 0, Upgrades.Price(player, upgrade))) return "The statue's eyes dim. Not enough coin.";
        return Upgrades.FoundText(upgrade);
    }

    private static void Buy(PlayerInfo player, UpgradeId upgrade)
    {
        if (player == null || Upgrades.IsMaxed(player, upgrade)) return;
        if (!Trade.TryPay(Upgrades.Price(player, upgrade))) return;

        if (Helper.IsHost())
        {
            UpgradeSync.Grant(player, upgrade);
            return;
        }

        UpgradeSync.RequestBuy(player.uid, upgrade);
    }
}
