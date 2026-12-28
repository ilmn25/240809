using System.Collections.Generic;
using UnityEngine;

/// <summary>Silent experience progression. Actions credit the nearest party player's XP;
/// filling the level bar levels up and queues an upgrade choice, which GUIMain.Update
/// prompts through Dialogue. Level/Xp/PendingLevelUps sync via PlayerSyncMessage.</summary>
public static class Xp
{
    private const float ShareRadius = 24f;
    private const int OfferCount = 3;
    private const int BaseMax = 60;
    private const int MaxGrowth = 40;
    private const float HitXpPerDamage = 0.25f;

    private static PlayerInfo _prompted;
    private static int _promptedPending;

    public static int MaxForLevel(int level) => BaseMax + (Mathf.Max(1, level) - 1) * MaxGrowth;

    public static void Give(PlayerInfo player, int amount)
    {
        if (player == null || amount <= 0) return;
        if (player.Level < 1) player.Level = 1;
        player.Xp += amount;
        while (player.Xp >= MaxForLevel(player.Level))
        {
            player.Xp -= MaxForLevel(player.Level);
            player.Level++;
            player.PendingLevelUps++;
        }
    }

    public static void GiveNearby(Vector3 position, int amount)
    {
        PlayerInfo target = EntityScan.FindNearestPlayer(position, ShareRadius, Controlled)
                            ?? EntityScan.FindNearestPlayer(position, ShareRadius, CanCollect);
        Give(target, amount);
    }

    public static void StructureHit(PlayerInfo player, int damage) => Hit(player, damage);

    public static void EnemyHit(PlayerInfo player, int damage) => Hit(player, damage);

    public static void Harvest(PlayerInfo player, ID id)
    {
        int amount = id switch
        {
            ID.FallenTree => 4,
            ID.MudPile or ID.RockPile => 2,
            _ => 0,
        };
        Give(player, amount);
    }

    private static void Hit(PlayerInfo player, int damage)
    {
        if (player == null || damage <= 0) return;
        Give(player, Mathf.Max(1, Mathf.CeilToInt(damage * HitXpPerDamage)));
    }

    public static void Enemy(Vector3 position, float healthMax, bool boss)
    {
        int amount = Mathf.Max(1, Mathf.CeilToInt(healthMax / 20f));
        GiveNearby(position, boss ? amount * 5 : amount);
    }

    public static void Passive(Vector3 position, float healthMax) =>
        GiveNearby(position, Mathf.Max(1, Mathf.CeilToInt(healthMax / 30f)));

    public static void Craft(Vector3 position, ID output) =>
        GiveNearby(position, CraftAmount(output));

    public static int CraftAmount(ID output) =>
        output is ID.Lead or ID.Steel or ID.Casing or ID.Glass ? 4 : 2;

    public static void UpdatePending()
    {
        PlayerInfo player = Main.PlayerInfo;
        if (player == null || player.Destroyed || player.PendingLevelUps <= 0)
        {
            _prompted = null;
            _promptedPending = 0;
            return;
        }
        if (Dialogue.Showing || Intermission.Active) return;
        if (_prompted == player && _promptedPending == player.PendingLevelUps) return;

        UpgradeId[] offers = Upgrades.RollOffers(player.uid + ":" + player.Level, OfferCount, player);
        if (offers.Length == 0)
        {
            if (Helper.IsHost()) player.PendingLevelUps--;
            _prompted = player;
            _promptedPending = player.PendingLevelUps;
            return;
        }

        Dialogue root = new Dialogue
        {
            Text = $"Level {player.Level} reached! Choose an upgrade.",
            Locked = true,
            Next = new Dictionary<string, Dialogue>(),
        };
        foreach (UpgradeId upgrade in offers)
        {
            UpgradeId choice = upgrade;
            root.Next[Upgrades.Label(choice)] = new Dialogue
            {
                OnOpen = () => CompleteChoice(player, choice),
            };
        }
        Dialogue.Target = root;
        Dialogue.Source = null;
        Dialogue.Show(true);
        if (!Dialogue.Showing) return;

        _prompted = player;
        _promptedPending = player.PendingLevelUps;
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void CompleteChoice(PlayerInfo player, UpgradeId upgrade)
    {
        Choose(player, upgrade);
        FloatingText.Say(player, Upgrades.FoundText(upgrade));
        Dialogue.Show(false);
    }

    private static void Choose(PlayerInfo player, UpgradeId upgrade)
    {
        if (player == null || player.PendingLevelUps <= 0) return;

        if (Helper.IsHost())
        {
            player.PendingLevelUps--;
            UpgradeSync.Grant(player, upgrade);
            return;
        }
        UpgradeSync.RequestChoose(player.uid, upgrade);
    }

    private static bool CanCollect(PlayerInfo player) => !player.IsDelver;

    private static bool Controlled(PlayerInfo player) => !player.IsDelver && player.controllerId != -1;
}
