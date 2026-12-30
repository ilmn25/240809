using UnityEngine;

[System.Serializable]
public class DiveMeta
{
    public const int LandingsPerQuota = 3;
    public const int MaxBellArmor = 3;
    public const int PartySize = 3;

    private const int Silver = Trade.CopperPerSilver;
    private const float QuotaGrowth = 1.5f;
    private const int BellArmorBaseCost = 5 * Silver;
    private const int ShipBaseCost = 10 * Silver;
    private const int BellBaseHealth = 150;
    private const int BellHealthPerArmor = 350;

    public static DiveMeta Inst;

    public int Money;
    public int BellArmor;
    public int ShipLevel;
    public int QuotaIndex;
    public int QuotaProgress;
    public int LandingsLeft;

    public static void Initialize()
    {
        Inst = Helper.FileLoad<DiveMeta>("DiveMeta") ?? new DiveMeta();
        if (Inst.LandingsLeft <= 0) Inst.LandingsLeft = LandingsPerQuota;
    }
    public static void Save() => Helper.FileSave(Inst, "DiveMeta");

    public int Quota => QuotaFor(QuotaIndex);
    public static int QuotaFor(int index) =>
        Mathf.RoundToInt(Dive.BaseQuota * LandingsPerQuota * Mathf.Pow(QuotaGrowth, index));

    public int BellArmorCost => (BellArmor + 1) * BellArmorBaseCost;
    public int ShipCost => (ShipLevel + 1) * ShipBaseCost;
    public static int BellHealthFor(int armor) => BellBaseHealth + armor * BellHealthPerArmor;

    public bool CanAfford(int cost) => Funds >= cost;

    public int Funds => Money + Trade.Count(ItemRecipe.Sources());

    public void Bank(int copper)
    {
        if (copper <= 0) return;
        Money += copper;
        QuotaProgress += copper;
        Save();
    }

    public void Spend(int cost)
    {
        if (cost <= 0) return;
        Pay(cost);
        Save();
    }

    public bool TryBuyBellArmor() => TryBuy(ref BellArmor, MaxBellArmor, BellArmorCost);
    public bool TryBuyShip() => TryBuy(ref ShipLevel, Ship.MaxLevel, ShipCost);

    private bool TryBuy(ref int level, int max, int cost)
    {
        if (level >= max || !CanAfford(cost)) return false;
        Pay(cost);
        level++;
        Save();
        return true;
    }

    private void Pay(int cost)
    {
        int banked = Mathf.Min(Money, cost);
        Money -= banked;
        if (cost > banked) Trade.TryPay(cost - banked);
    }

    /// <summary>Counts one ended landing (extract or wipe). Returns true when the quota
    /// check fails and the company is done: the run's meta is reset.</summary>
    public bool CompleteLanding()
    {
        if (LandingsLeft > 1)
        {
            LandingsLeft--;
            Save();
            return false;
        }
        if (QuotaProgress >= Quota)
        {
            QuotaIndex++;
            QuotaProgress = 0;
            LandingsLeft = LandingsPerQuota;
            Save();
            return false;
        }
        Reset();
        return true;
    }

    public static void ResetRun() => Inst?.Reset();

    private void Reset()
    {
        Money = 0;
        BellArmor = 0;
        ShipLevel = 0;
        QuotaIndex = 0;
        QuotaProgress = 0;
        LandingsLeft = LandingsPerQuota;
        Save();
    }
}
