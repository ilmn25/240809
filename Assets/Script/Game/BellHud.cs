using UnityEngine;

public static class BellHud
{
    private const int BarCells = 12;
    private const string Dim = "#9AA0A6";
    private const string CollectionColor = "#FFB74D";
    private const string QuotaColor = "#FFEE58";

    public static string Text()
    {
        if (Save.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        Save save = Save.Inst;
        int progress = Dive.QuotaProgress;
        string text = $"<color={Dim}>CREDIT</color> {Trade.Format(save.Credit)}\n" +
                      $"<color={QuotaColor}>QUOTA</color> <color={QuotaColor}>{AsciiBar.Of(Mathf.Min(progress, save.Quota), save.Quota, BarCells)} {progress}/{save.Quota}</color>\n" +
                      $"<color={Dim}>DAYS</color> {save.DaysLeft} left";

        float countdown = CollectionBell.Countdown;
        if (countdown > 0f)
            text += $"\n<color={CollectionColor}>COLLECT</color> {Mathf.CeilToInt(countdown)}s";
        return text;
    }
}
