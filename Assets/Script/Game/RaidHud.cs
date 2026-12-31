using UnityEngine;

public static class RaidHud
{
    private const int BarCells = 12;
    private const string Red = "#EF5350";
    private const string Dim = "#9AA0A6";
    private const string QuotaColor = "#FFEE58";

    public static string Text()
    {
        if (!Raid.Visible) return "";

        if (!Raid.Active)
        {
            bool breaking = Raid.BreakRemaining > 0f;
            float remaining = breaking ? Raid.BreakRemaining : Environment.NightCountdown;
            float total = breaking ? Raid.BreakDuration : Environment.CycleLength;
            string lead = breaking ? $"Wave {Raid.Wave} cleared. Next wave in"
                : Raid.Wave == 0 ? "The raid arrives in" : $"Wave {Raid.Wave} cleared. Next wave in";
            string countdown = AsciiBar.Of(remaining / total, BarCells);
            return $"<color={Red}>RAID</color>\n" +
                   $"<color={Dim}>{lead} {Mathf.CeilToInt(remaining)}s</color>\n" +
                   $"<color={Red}>{countdown}</color>";
        }

        string bar = AsciiBar.Of(Raid.Kills, Raid.Quota, BarCells);
        return $"<color={Red}>RAID: {Raid.Name}</color>  Wave {Raid.Wave}\n" +
               $"<color={Red}>{bar}</color> <color={Dim}>{Raid.Quota - Raid.Kills} left</color>";
    }

    public static string Status()
    {
        if (Save.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        Save save = Save.Inst;
        int progress = Dive.QuotaProgress;
        return $"<color={Dim}>CREDIT</color> {Trade.Format(save.Credit)}\n" +
               $"<color={QuotaColor}>QUOTA</color> <color={QuotaColor}>{AsciiBar.Of(Mathf.Min(progress, save.Quota), save.Quota, BarCells)} {progress}/{save.Quota}</color>\n" +
               $"<color={Dim}>DAYS</color> {save.DaysLeft} left";
    }
}
