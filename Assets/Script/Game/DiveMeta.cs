using UnityEngine;

[System.Serializable]
public class DiveMeta
{
    public static DiveMeta Inst;

    public int Money;
    public int PartyBonus;
    public int BellArmor;
    public int HardDive;

    public const int MaxPartyBonus = 2;
    public const int MaxBellArmor = 3;
    public const int MaxHardDive = 2;

    private const int Silver = Trade.CopperPerSilver;

    public static void Initialize() => Inst = Helper.FileLoad<DiveMeta>("DiveMeta") ?? new DiveMeta();
    public static void Save() => Helper.FileSave(Inst, "DiveMeta");

    public int PartyCost => (PartyBonus + 1) * 10 * Silver;
    public int BellArmorCost => (BellArmor + 1) * 5 * Silver;
    public int HardDiveCost => (HardDive + 1) * 10 * Silver;

    public static int MaxDelvers => 3 + (Inst?.PartyBonus ?? 0);
    public static int BellHealthFor(int armor) => 500 + armor * 350;

    public void AddMoney(int copper)
    {
        if (copper <= 0) return;
        Money += copper;
        Save();
    }

    public bool TryBuyParty() => TryBuy(ref PartyBonus, MaxPartyBonus, PartyCost);
    public bool TryBuyBellArmor() => TryBuy(ref BellArmor, MaxBellArmor, BellArmorCost);
    public bool TryBuyHardDive() => TryBuy(ref HardDive, MaxHardDive, HardDiveCost);

    private bool TryBuy(ref int level, int max, int cost)
    {
        if (level >= max || Money < cost) return false;
        Money -= cost;
        level++;
        Save();
        return true;
    }
}
