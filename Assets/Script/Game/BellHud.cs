using UnityEngine;

public static class BellHud
{
    private const int BarCells = 12;
    private const string Dim = "#9AA0A6";
    private const string ExtractColor = "#FFB74D";

    public static string Text()
    {
        if (Save.Inst == null || DiveMeta.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        DiveMeta meta = DiveMeta.Inst;
        DivingBellInfo bell = Dive.InDive ? Dive.Bell : null;
        bool bellAlive = bell != null && !bell.Destroyed;
        float bellMax = bellAlive ? bell.MaxHealth : DiveMeta.BellHealthFor(meta.BellArmor);
        float bellHealth = bellAlive ? bell.Health : bellMax;

        string text = $"<color={Dim}>BELL</color> {AsciiBar.Of(bellMax > 0f ? bellHealth / bellMax : 0f, BarCells)} {Mathf.CeilToInt(bellHealth)}/{Mathf.CeilToInt(bellMax)}";

        float countdown = CollectionBell.Countdown;
        if (countdown > 0f)
            text += $"\n<color={ExtractColor}>EXTRACT</color> {Mathf.CeilToInt(countdown)}s";
        return text;
    }
}
