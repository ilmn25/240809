using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeCacheInfo : HarvestableInfo
{
    protected override void OnHarvest(HarvestableDefinition definition)
    {
        Audio.PlaySFX(SfxID.Item, position);
        SpriteDebris.Spawn(SpriteRenderer);
        UpgradeCacheMachine.Open(uid);
        Destroy();
    }

    public override void AbstractHit(Projectile projectile) { }

    public override void Destroy()
    {
        World.Inst[World.GetChunkCoordinate(position)].StaticEntity.Remove(this);
        if (World.Inst.Map != null)
        {
            World.Inst.Map.Dirty = true;
            World.Inst.Map.ResetMarkers();
        }
        base.Destroy();
    }
}

public class UpgradeCacheMachine : StructureMachine
{
    private const int ChoiceCount = 3;

    public static Info CreateInfo()
    {
        return new UpgradeCacheInfo
        {
            Health = 100,
            SpawnsRubble = false,
        };
    }

    public override void OnSetup()
    {
        base.OnSetup();
        SpriteRenderer.sprite = Cache.LoadSprite("Sprite/" + ID.Skeleton);
    }

    public static void Open(string cacheUid)
    {
        Dialogue.Target = BuildDialogue(cacheUid);
        Dialogue.Source = null;
        Dialogue.Show(true);
    }

    private static Dialogue BuildDialogue(string cacheUid)
    {
        Dialogue root = new Dialogue
        {
            Text = "You found something...",
            Next = new Dictionary<string, Dialogue>(),
            Locked = true,
        };

        foreach (UpgradeId upgrade in Upgrades.RollOffers(cacheUid, ChoiceCount))
        {
            UpgradeId choice = upgrade;
            root.Next[Upgrades.Label(choice)] = new Dialogue
            {
                Text = Upgrades.FoundText(choice),
                OnOpen = () => Claim(cacheUid, choice),
            };
        }
        return root;
    }

    private static void Claim(string cacheUid, UpgradeId upgrade)
    {
        PlayerInfo player = Main.PlayerInfo;
        if (player == null) return;

        if (Helper.IsHost())
            Upgrades.Apply(player, upgrade);
        else
            UpgradeSync.Request(cacheUid, player.uid, upgrade);
    }
}
