using System.Collections.Generic;
using UnityEngine;

public static class PointLights
{
    private struct Source
    {
        public Light Light;
        public Color Color;
    }

    private static readonly List<Source> Sources = new List<Source>();

    public static void Register(Light light, Color color)
    {
        if (light == null) return;
        Source entry = new Source { Light = light, Color = color };
        for (int i = 0; i < Sources.Count; i++)
        {
            if (Sources[i].Light != light) continue;
            Sources[i] = entry;
            return;
        }
        Sources.Add(entry);
    }

    /// <summary>Colour of the strongest registered glow, dimmed by distance so its pull on the
    /// player spotlight fades to nothing at the light's range edge.</summary>
    public static bool TryBrightestAt(Vector3 position, out Color color)
    {
        color = default;
        float brightness = 0f;
        for (int i = Sources.Count - 1; i >= 0; i--)
        {
            Light source = Sources[i].Light;
            if (source == null)
            {
                Sources.RemoveAt(i);
                continue;
            }
            if (!source.isActiveAndEnabled || source.intensity <= 0f || source.range <= 0f) continue;

            float distance = Mathf.Sqrt((source.transform.position - position).sqrMagnitude);
            if (distance >= source.range) continue;

            float falloff = 1f - distance / source.range;
            float value = Brightness(Sources[i].Color) * falloff;
            if (value <= brightness) continue;
            brightness = value;
            color = Sources[i].Color * falloff;
        }
        return brightness > 0f;
    }

    private static float Brightness(Color color) => (color.r + color.g + color.b) / 3f;
}
