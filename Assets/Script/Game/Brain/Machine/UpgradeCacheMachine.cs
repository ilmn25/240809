using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class UpgradeCacheInfo : SpriteStructureInfo
{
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

public class UpgradeCacheMachine : StructureMachine, IActionSecondaryInteract
{
    private const int ChoiceCount = 3;

    private MessageState _state;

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

    public override void OnStart()
    {
        base.OnStart();
        _state = new MessageState(BuildDialogue());
        AddState(_state);
    }

    private Dialogue BuildDialogue()
    {
        Dialogue root = new Dialogue
        {
            Text = "You found something...",
            Next = new Dictionary<string, Dialogue>(),
        };

        foreach (UpgradeId upgrade in Upgrades.RollOffers(Info.uid, ChoiceCount))
        {
            UpgradeId choice = upgrade;
            root.Next[Upgrades.Label(choice)] = new Dialogue
            {
                Text = Upgrades.FoundText(choice),
                OnOpen = () => Claim(choice),
            };
        }
        return root;
    }

    private void Claim(UpgradeId upgrade)
    {
        PlayerInfo player = Main.PlayerInfo;
        if (player == null) return;

        if (Helper.IsHost())
        {
            Upgrades.Apply(player, upgrade);
            Info.Destroy();
        }
        else
            UpgradeSync.Request(Info.uid, player.uid, upgrade);

        Dialogue.Show(false);
    }

    public void OnActionSecondary(Info info)
    {
        if (IsCurrentState<DefaultState>() && !Info.Destroyed)
            SetState<MessageState>();
    }
}
