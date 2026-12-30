using System.Collections.Generic;
using UnityEngine;

/// <summary>Shows the Questmaster's dialogue. On interact it reports the active
/// quest's objective; if the objective is already done, it hands in the quest,
/// drops the rewards, and the next interact offers a new task.</summary>
public class QuestmasterState : DialogueState
{
    public QuestmasterState() : base(null) { }

    public override void OnEnterState()
    {
        if (Main.GUIDialogue.activeSelf)
        {
            Info.CancelTarget();
            return;
        }

        Quest quest = Questmaster.Current;
        if (quest == null)
            DialogueData = new Dialogue
            {
                Text = "Work's piling up. Which job will you take?",
                Sprite = QuestSprite(),
                Next = OfferNodes(),
            };
        else if (quest.IsComplete())
        {
            Questmaster.CompleteQuest(Machine.transform.position);
            DialogueData = new Dialogue
            {
                Text = "Done already? " + quest.CompleteText,
                Sprite = QuestSprite(),
            };
        }
        else
            DialogueData = new Dialogue
            {
                Text = "Another task, then. " + quest.Describe(),
                Sprite = QuestSprite(),
            };

        base.OnEnterState();
    }

    public override void OnUpdateState()
    {
        if (Main.Player == null)
            Machine.SetState<DefaultState>();
        else
            base.OnUpdateState();
    }

    private static Dictionary<string, Dialogue> OfferNodes()
    {
        Dictionary<string, Dialogue> nodes = new();
        foreach (Quest offer in Questmaster.Offers())
        {
            Quest accepted = offer;
            nodes[$"{offer.Label} · {RewardText(offer)}"] = new Dialogue
            {
                Text = offer.Objective,
                Sprite = QuestSprite(),
                OnOpen = () => Questmaster.Accept(accepted),
            };
        }
        return nodes;
    }

    private static string RewardText(Quest quest)
    {
        List<string> parts = new();
        foreach (KeyValuePair<ID, int> reward in quest.Rewards)
            parts.Add($"{reward.Value} {Helper.ToDisplayName(reward.Key)}");
        if (quest.RewardCredits > 0)
            parts.Add(Trade.PlainFormat(quest.RewardCredits));
        return string.Join(", ", parts);
    }

    private static Sprite QuestSprite() => Cache.LoadSprite("Sprite/Questmaster");
}
