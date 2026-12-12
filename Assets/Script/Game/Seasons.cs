using UnityEngine;

public enum Season
{
    Autumn, Winter, Spring, Summer,
}

public static class Seasons
{
    public const int DaysPerSeason = 20;
    private const int DaysPerYear = DaysPerSeason * 4;

    public static Season Current => (Season)(((Save.Inst.day - 1) / DaysPerSeason) % 4);

    public static bool IsWinter => Current == Season.Winter;

    // +1 at midsummer, -1 at midwinter, crossing zero between seasons.
    public static float Temperature
    {
        get
        {
            float phase = ((Save.Inst.day - 1) % DaysPerYear) / (float)DaysPerYear;
            return -Mathf.Cos((phase - 0.375f) * Mathf.PI * 2f);
        }
    }
}
