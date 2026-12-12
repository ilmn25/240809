using UnityEngine;

public static class Torch
{
    public static readonly Color Color = new Color(0.66f, 0.58f, 0.5f);
    public const float LightRange = 9.75f;

    public static bool IsLit(ItemSlot slot) =>
        slot is { Durability: > 0 } && slot.Info is { Glow: true };
}

