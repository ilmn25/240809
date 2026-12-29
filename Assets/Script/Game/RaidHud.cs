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
            string lead = Raid.Wave == 0 ? "The raid arrives in" : $"Wave {Raid.Wave} cleared. Next raid in";
            string countdown = AsciiBar.Of(Environment.NightCountdown / Environment.CycleLength, BarCells);
            return $"<color={Red}>RAID</color>\n" +
                   $"<color={Dim}>{lead} {Mathf.CeilToInt(Environment.NightCountdown)}s</color>\n" +
                   $"<color={Red}>{countdown}</color>";
        }

        string bar = AsciiBar.Of(Raid.Kills, Raid.Quota, BarCells);
        return $"<color={Red}>RAID: {Raid.Name}</color>  Wave {Raid.Wave}\n" +
               $"<color={Red}>{bar}</color> <color={Dim}>{Raid.Quota - Raid.Kills} left</color>";
    }

    public static string Status()
    {
        if (Save.Inst == null || DiveMeta.Inst == null) return "";
        if (!World.IsHub && !Dive.InDive) return "";

        DiveMeta meta = DiveMeta.Inst;
        DivingBellInfo bell = Dive.InDive ? Dive.Bell : null;
        bool bellAlive = bell != null && !bell.Destroyed;
        float bellMax = bellAlive ? bell.MaxHealth : DiveMeta.BellHealthFor(meta.BellArmor);
        float bellHealth = bellAlive ? bell.Health : bellMax;

        int cargo = Dive.InDive && !Dive.Resolved ? Dive.Cargo : 0;
        int progress = meta.QuotaProgress + cargo;
        return $"<color={Dim}>BANK</color> {Trade.Format(meta.Funds)}\n" +
               $"<color={QuotaColor}>QUOTA</color> <color={QuotaColor}>{AsciiBar.Of(Mathf.Min(progress, meta.Quota), meta.Quota, BarCells)} {progress}/{meta.Quota}</color>\n" +
               $"<color={Dim}>BELL</color> {AsciiBar.Of(bellMax > 0f ? bellHealth / bellMax : 0f, BarCells)} {Mathf.CeilToInt(bellHealth)}/{Mathf.CeilToInt(bellMax)}\n" +
               $"<color={Dim}>LANDINGS</color> {meta.LandingsLeft} left";
    }
}
