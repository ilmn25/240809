using UnityEngine;

public static class SiegeHud
{
    private const int BarCells = 12;
    private const string Red = "#EF5350";
    private const string Dim = "#9AA0A6";
    private const string QuotaColor = "#FFEE58";

    public static string Text()
    {
        if (!Siege.Visible) return "";

        if (!Siege.Active)
        {
            bool breaking = Siege.BreakRemaining > 0f;
            float remaining = breaking ? Siege.BreakRemaining : Environment.NightCountdown;
            float total = breaking ? Siege.BreakDuration : Environment.CycleLength;
            string lead = breaking ? $"Wave {Siege.Wave} cleared. Next wave in"
                : Siege.Wave == 0 ? "The siege arrives in" : $"Wave {Siege.Wave} cleared. Next wave in";
            string countdown = AsciiBar.Of(remaining / total, BarCells);
            return $"<color={Red}>SIEGE</color>\n" +
                   $"<color={Dim}>{lead} {Mathf.CeilToInt(remaining)}s</color>\n" +
                   $"<color={Red}>{countdown}</color>";
        }

        string bar = AsciiBar.Of(Siege.Spawned, Siege.Quota, BarCells);
        return $"<color={Red}>SIEGE: {Siege.Name}</color>  Wave {Siege.Wave}\n" +
               $"<color={Red}>{bar}</color> <color={Dim}>{Siege.Quota - Siege.Spawned} left</color>";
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
