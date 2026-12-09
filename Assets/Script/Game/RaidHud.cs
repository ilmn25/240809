using UnityEngine;

public static class RaidHud
{
    private const int BarCells = 12;
    private const string Red = "#EF5350";
    private const string Dim = "#9AA0A6";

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
}
