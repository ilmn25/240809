using UnityEngine;

public static class AsciiBar
{
    public static string Of(float fill, int cells) => "<mspace=0.6em>" + Plain(fill, cells) + "</mspace>";

    public static string Of(int current, int max, int cells) =>
        Of(max > 0 ? (float)current / max : 0f, cells);

    /// <summary>Same bar without rich-text tags, for IMGUI labels.</summary>
    public static string Plain(float fill, int cells)
    {
        int filled = Mathf.Clamp(Mathf.RoundToInt(cells * Mathf.Clamp01(fill)), 0, cells);
        return "[" + new string('=', filled) + new string('-', cells - filled) + "]";
    }
}
