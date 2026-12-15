using System.Collections.Generic;
using UnityEngine;

public abstract class RecruitmentNPCMachine : TravellerNPCMachine
{
    protected abstract string Backstory { get; }
    protected abstract string RecruitText { get; }

    protected virtual ID CostItem => ID.Null;
    protected virtual int CostAmount => 0;
    protected virtual int CostCoins => 0;
    protected virtual float HealthScale => 1f;
    protected virtual ID Weapon => ID.CrudeHatchet;

    protected override EncounterDirector.Kind EncounterKind => EncounterDirector.Kind.Survivor;

    protected virtual string RecruitTerms => "joins for good";

    protected string CostText => Trade.Format(CostItem, CostAmount, CostCoins, "free");

    protected bool CanAfford() => Trade.CanAfford(CostItem, CostAmount, CostCoins);

    protected void Pay() => Trade.TryPay(CostItem, CostAmount, CostCoins);

    public override void OnStart()
    {
        base.OnStart();

        if (HealthScale >= 1f) return;
        Info.HealthMax = Mathf.Max(1, Mathf.RoundToInt(Info.HealthMax * HealthScale));
        Info.Health = Info.HealthMax;
    }

    protected override void ShowMenu(PlayerInfo payer)
    {
        Dictionary<string, Dialogue> options = new Dictionary<string, Dialogue>();

        string cost = Trade.Colored(CostText, CanAfford());
        if (CanAfford())
        {
            options[$"Recruit ({cost}, {RecruitTerms})"] = new Dialogue
            {
                Text = RecruitText,
                Sprite = Portrait,
                OnOpen = () => Recruit(payer),
            };
        }
        else
        {
            options[$"Recruit ({cost}, {RecruitTerms})"] = Line($"\"{CostText}, friend. And you don't have it.\"");
        }

        options["Ask who they are"] = Line(Backstory);
        options["Send them on their way"] = new Dialogue
        {
            Text = "\"Suit yourself. Safe travels.\"",
            Sprite = Portrait,
            OnOpen = Depart,
        };

        ShowRoot(options);
    }

    protected virtual void Recruit(PlayerInfo payer)
    {
        if (Save.Inst == null || payer?.Storage == null) return;
        if (!CanAfford()) return;

        Pay();
        OnRecruited();
        Depart();
    }

    protected abstract void OnRecruited();
}
