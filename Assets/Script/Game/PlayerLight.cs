using UnityEngine;

/// <summary>Drives the player spotlight colour from the strongest glow around the player.</summary>
public static class PlayerLight
{
    private const float ColorFadeSpeed = 4f;
    private static readonly Color TorchColor = new Color(0.66f, 0.58f, 0.5f);

    /// <summary>Ambient colour of the current environment; a new moon is black.</summary>
    public static Color BaseColor = Color.white;

    public static void Update()
    {
        if (Main.SpotLight == null || Save.Inst == null || Main.PlayerInfo == null || World.Inst == null) return;

        Color target = BaseColor;
        if (IsHoldingLight() && Brightness(TorchColor) > Brightness(target)) target = TorchColor;
        if (WorldLights.TryBrightestAt(Main.PlayerInfo.position, out Color glow) && Brightness(glow) > Brightness(target))
            target = glow;

        Main.SpotLight.color = Color.Lerp(Main.SpotLight.color, target, Mathf.Clamp01(ColorFadeSpeed * Time.deltaTime));
    }

    private static float Brightness(Color color) => (color.r + color.g + color.b) / 3f;

    private static bool IsHoldingLight()
    {
        ItemSlot held = Inventory.Held;
        return held is { Stack: > 0 } && held.Info != null && held.Info.Glow;
    }
}
