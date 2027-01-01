using UnityEngine;

public static class BellHud
{
    private const int BarCells = 12;
    private const string Dim = "#9AA0A6";
    private const string CollectionColor = "#FFB74D";

    public static string Text()
    {
        if (Save.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        Save save = Save.Inst;
        DivingBellInfo bell = Dive.InDive ? Dive.Bell : null;
        bool bellAlive = bell != null && !bell.Destroyed;
        float bellMax = bellAlive ? bell.MaxHealth : Save.BellHealthFor(save.BellArmor);
        float bellHealth = bellAlive ? bell.Health : bellMax;

        string text = $"<color={Dim}>BELL</color> {AsciiBar.Of(bellMax > 0f ? bellHealth / bellMax : 0f, BarCells)} {Mathf.CeilToInt(bellHealth)}/{Mathf.CeilToInt(bellMax)}";

        float countdown = CollectionBell.Countdown;
        if (countdown > 0f)
            text += $"\n<color={CollectionColor}>COLLECT</color> {Mathf.CeilToInt(countdown)}s";
        return text + "\n" + BellSignal.Hud();
    }
}
