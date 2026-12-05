using UnityEngine;

public class MercenaryMachine : PassiveNPCMachine, IActionSecondaryInteract
{
    /// <summary>Hire price in copper (5 silver).</summary>
    public const int HireCost = 5 * Trade.CopperPerSilver;
    public const float CompanionDuration = 45f;

    public MercenaryTentMachine Tent;

    protected override ID DefensiveWeapon => ID.CrudeHatchet;

    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.CharSprite = ID.Raider;
        return info;
    }

    public void OnActionSecondary(Info info)
    {
        BeginInteraction();

        int carried = Trade.Count(ItemRecipe.Sources());
        if (carried < HireCost)
        {
            Dialogue.ShowEvent($"\"I need {Trade.Format(HireCost)}. You only have {Trade.Format(carried)}.\"");
            return;
        }
        ShowMenu();
    }

    /// <summary>Offers a short contract and hires on the spot.</summary>
    private void ShowMenu()
    {
        ShowDialogue(new Dialogue
        {
            Text = $"\"Need a hand? {Trade.Format(HireCost)} for a short contract.\"",
            OnOpen = CompleteHire,
        });
    }

    private void CompleteHire()
    {
        if (Save.Inst == null) return;
        if (!Trade.TryPay(HireCost)) return;

        SpawnCompanion(ID.Raider, CompanionDuration);

        Tent?.Consume();

        Info.Destroy();
        Unload();
    }
}
