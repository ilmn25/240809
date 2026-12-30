using UnityEngine;

public abstract class ContractableNPCMachine : RecruitmentNPCMachine
{
    protected abstract int ContractWaves { get; }

    protected override string RecruitTerms => $"{ContractWaves} waves";

    protected static int WavesForCost(int cost) =>
        Mathf.Clamp(10 + cost / Item.ValueUnit * 2, 10, 20);

    protected override void OnRecruited() => HireCompanion();

    protected void HireCompanion()
    {
        DelverMachine.Spawn(transform.position, Info.CharSprite, persist: false,
            contractWaves: ContractWaves, startingWeapon: Weapon);
    }
}
