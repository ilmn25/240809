public static class Dive
{
    public const int BaseQuota = 5 * Trade.CopperPerSilver;

    public static DivingBellInfo Bell;
    public static bool Resolved;
    public static bool LastVictory;
    public static int LastDeposited;
    public static int LastQuota;

    public static int Quota => Bell != null && Bell.Quota > 0 ? Bell.Quota : BaseQuota;
    public static int Deposited => ValueOf(Bell?.Storage);
    public static bool QuotaMet => Deposited >= Quota;

    public static void Reset()
    {
        Bell = null;
        Resolved = false;
        LastVictory = false;
        LastDeposited = 0;
        LastQuota = 0;
    }

    public static int ValueOf(Storage storage)
    {
        if (storage?.List == null) return 0;

        int total = 0;
        foreach (ItemSlot slot in storage.List)
        {
            if (slot == null || slot.ID == ID.Null || slot.Stack <= 0) continue;
            total += Trade.Worth(slot.ID) * slot.Stack;
        }
        return total;
    }

    public static void Resolve()
    {
        if (Resolved) return;
        Resolved = true;

        LastQuota = Quota;
        LastDeposited = Deposited;
        LastVictory = LastDeposited >= LastQuota;
        if (Helper.IsHost() && DiveMeta.Inst != null)
            DiveMeta.Inst.AddMoney(LastDeposited);
        if (Save.Inst != null)
        {
            Saves.DeleteSave(Save.Inst.id);
            Save.Inst.id = null;
        }

        GUIMain.GUIMenu?.ShowDeath();
    }
}
