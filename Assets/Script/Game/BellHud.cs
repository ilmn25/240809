using UnityEngine;

public static class BellHud
{
    private const int BarCells = 12;
    private const string Dim = "#9AA0A6";
    private const string CollectionColor = "#FFB74D";
    private const string QuotaColor = "#FFEE58";
    private const string CreditColor = "#FFD54F";
    private const string Red = "#EF5350";
    private const string Body = "#E6E6E6";

    public static string Text()
    {
        if (Save.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        Save save = Save.Inst;
        int progress = Dive.QuotaProgress;
        string daysColor = save.DaysLeft <= 1 ? Red : Body;
        string text = $"<color={Dim}>CREDIT</color> <color={CreditColor}>{Trade.Format(save.Credit)}</color>   " +
                      $"<color={Dim}>DAYS</color> <color={daysColor}>{save.DaysLeft} left</color>\n" +
                      $"<color={QuotaColor}>QUOTA</color> <color={QuotaColor}>{AsciiBar.Of(Mathf.Min(progress, save.Quota), save.Quota, BarCells)} {progress}/{save.Quota}</color>";

        float countdown = CollectionBell.Countdown;
        if (countdown > 0f)
            text += $"\n<color={CollectionColor}>COLLECT</color> {Mathf.CeilToInt(countdown)}s";
        return text;
    }
}
