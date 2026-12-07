using UnityEngine;

public abstract class ContractableNPCMachine : RecruitmentNPCMachine
{
    protected abstract int ContractWaves { get; }

    protected override string RecruitTerms => $"{ContractWaves} waves";

    protected static int WavesForCost(int copper) =>
        Mathf.Clamp(10 + copper / Trade.CopperPerSilver * 2, 10, 20);

    protected override void OnRecruited() => HireCompanion();

    protected void HireCompanion()
    {
        DelverMachine.Spawn(transform.position, Info.CharSprite, persist: false,
            contractWaves: ContractWaves, startingWeapon: Weapon);
    }
}
