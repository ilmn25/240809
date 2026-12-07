using System.Collections.Generic;
using UnityEngine;

public static class WorldLights
{
    private static readonly List<Light> Sources = new List<Light>();

    public static void Register(Light light)
    {
        if (light == null || Sources.Contains(light)) return;
        Sources.Add(light);
    }

    /// <summary>Brightest light colour covering the position.</summary>
    public static bool TryBrightestAt(Vector3 position, out Color color)
    {
        color = default;
        float brightness = 0f;
        for (int i = Sources.Count - 1; i >= 0; i--)
        {
            Light source = Sources[i];
            if (source == null)
            {
                Sources.RemoveAt(i);
                continue;
            }
            if (!source.isActiveAndEnabled || source.intensity <= 0f || source.range <= 0f) continue;
            if ((source.transform.position - position).sqrMagnitude >= source.range * source.range) continue;

            float value = Brightness(source.color);
            if (value <= brightness) continue;
            brightness = value;
            color = source.color;
        }
        return brightness > 0f;
    }

    private static float Brightness(Color color) => (color.r + color.g + color.b) / 3f;
}
