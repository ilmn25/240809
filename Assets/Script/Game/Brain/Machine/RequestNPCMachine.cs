using System.Collections.Generic;

/// <summary>A traveller who asks for something and pays for it — the reverse of a
/// survivor: nobody joins the party, but handing over the requested goods earns a
/// reward. They wait where they appear, ask on interact, and move on once served
/// or when dusk falls. Each subclass only fills in what they want, what they give and what they
/// say.</summary>
public abstract class RequestNPCMachine : TravellerNPCMachine
{
    /// <summary>Spoken as they take what they asked for.</summary>
    protected abstract string Thanks { get; }

    /// <summary>Item they ask for, or <see cref="ID.Null"/> for none.</summary>
    protected virtual ID RequestItem => ID.Null;
    protected virtual int RequestAmount => 1;
    /// <summary>Copper they ask for, or 0 for none.</summary>
    protected virtual int RequestCoins => 0;

    /// <summary>Item they hand over, or <see cref="ID.Null"/> for none.</summary>
    protected virtual ID RewardItem => ID.Null;
    protected virtual int RewardAmount => 1;
    /// <summary>Copper they hand over, or 0 for none.</summary>
    protected virtual int RewardCoins => 0;

    protected override EncounterDirector.Kind EncounterKind => EncounterDirector.Kind.Petitioner;

    private bool CanAfford() => Trade.CanAfford(RequestItem, RequestAmount, RequestCoins);

    private void Pay() => Trade.TryPay(RequestItem, RequestAmount, RequestCoins);

    /// <summary>What they ask for, phrased for a dialogue line.</summary>
    private string RequestText => Trade.Format(RequestItem, RequestAmount, RequestCoins, "free");

    /// <summary>Hands the reward over to the payer.</summary>
    private void Grant(PlayerInfo payer)
    {
        if (payer?.Storage == null) return;
        if (RewardCoins > 0) Trade.Pay(payer.Storage, RewardCoins);
        if (RewardItem != ID.Null) payer.Storage.CreateAndAddItem(RewardItem, RewardAmount);
    }

    /// <summary>A short menu: hand the goods over, or walk away.</summary>
    protected override void ShowMenu(PlayerInfo payer)
    {
        Dictionary<string, Dialogue> options = new Dictionary<string, Dialogue>();

        string request = Trade.Colored(RequestText, CanAfford());
        if (CanAfford())
        {
            options[$"Hand over {request}"] = new Dialogue
            {
                Text = Thanks,
                Sprite = Portrait,
                OnOpen = () => Exchange(payer),
            };
        }
        else
        {
            options[$"Hand over {request}"] = Line($"Not enough {RequestText}.");
        }

        options["Not now"] = new Dialogue
        {
            Text = "\"Suit yourself.\"",
            Sprite = Portrait,
            OnOpen = Depart,
        };

        ShowRoot(options);
    }

    /// <summary>Takes the asking price, hands over the reward, and moves on.</summary>
    private void Exchange(PlayerInfo payer)
    {
        if (Save.Inst == null || payer?.Storage == null) return;
        if (!CanAfford()) return;

        Pay();
        Grant(payer);
        Depart();
    }
}