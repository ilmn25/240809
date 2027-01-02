using UnityEngine;

public abstract class ContractableNPCMachine : RecruitmentNPCMachine
{
    protected abstract int ContractDays { get; }

    protected override string RecruitTerms => ContractDays == 1 ? "1 day" : $"{ContractDays} days";

    protected static int DaysForCost(int cost) =>
        Mathf.Clamp(1 + cost / Item.ValueUnit / 2, 1, 3);

    protected override void OnRecruited() => HireCompanion();

    protected void HireCompanion()
    {
        DelverMachine.Spawn(transform.position, Info.CharSprite, persist: false,
            contractDays: ContractDays, startingWeapon: Weapon);
    }
}
