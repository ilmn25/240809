using UnityEngine;

public static class SiegeHud
{
    private const int BarCells = 12;
    private const string Red = "#EF5350";
    private const string Dim = "#9AA0A6";
    private const string Good = "#A5D6A7";
    private const string Warn = "#FFB74D";
    private const float WarnFraction = 0.3f;
    private const float GoodFraction = 0.6f;

    public static string Text()
    {
        if (!Siege.Visible) return "";

        if (!Siege.Active)
        {
            bool breaking = Siege.BreakRemaining > 0f;
            float remaining = breaking ? Siege.BreakRemaining : Environment.NightCountdown;
            float total = breaking ? Siege.BreakDuration : Environment.CycleLength;
            string label = breaking ? "Next wave in" : "Night arrives in";
            string countdown = AsciiBar.Of(remaining / total, BarCells);
            return $"<color={Dim}>{label} {Mathf.CeilToInt(remaining)}s</color>\n" +
                   $"<color={Red}>{countdown}</color>";
        }

        string bar = AsciiBar.Of(Siege.Spawned, Siege.Quota, BarCells);
        return $"<color={Red}>SIEGE: {Siege.Name}</color>  Wave {Siege.Wave}\n" +
               $"<color={Red}>{bar}</color>";
    }

    public static string Status()
    {
        if (Save.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        Save save = Save.Inst;
        DivingBellInfo bell = Dive.InDive ? Dive.Bell : null;
        float bellMax = bell != null ? bell.MaxHealth : Save.BellHealthFor(save.BellArmor);
        float bellHealth = bell == null ? bellMax : bell.Destroyed ? 0f : bell.Health;
        float fraction = bellMax > 0f ? bellHealth / bellMax : 0f;
        string color = fraction > GoodFraction ? Good : fraction > WarnFraction ? Warn : Red;
        return $"<color={Dim}>BELL</color> <color={color}>{AsciiBar.Of(fraction, BarCells)} {Mathf.CeilToInt(bellHealth)}/{Mathf.CeilToInt(bellMax)}</color>";
    }
}
