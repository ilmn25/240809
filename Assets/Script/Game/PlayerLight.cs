using UnityEngine;

/// <summary>Drives the player spotlight colour from the strongest glow around the player.</summary>
public static class PlayerLight
{
    private const float ColorFadeSpeed = 4f;

    /// <summary>Ambient colour of the current environment; a new moon is black.</summary>
    public static Color BaseColor = Color.white;

    public static void Update()
    {
        if (Main.SpotLight == null || Save.Inst == null || Main.PlayerInfo == null || World.Inst == null) return;

        Color target = BaseColor;
        if (Environment.IsNight(Save.Inst.weather))
        {
            if (IsHoldingLight() && PointLights.Brightness(Torch.Color) > PointLights.Brightness(target)) target = Torch.Color;
            if (PointLights.TryBrightestAt(Main.PlayerInfo.position, out Color glow) && PointLights.Brightness(glow) > PointLights.Brightness(target))
                target = glow;
        }

        Main.SpotLight.color = Color.Lerp(Main.SpotLight.color, target, Mathf.Clamp01(ColorFadeSpeed * Time.deltaTime));
    }

    private static bool IsHoldingLight()
    {
        ItemSlot held = Inventory.Held;
        return held is { Stack: > 0 } && held.Info != null && held.Info.Glow;
    }
}
