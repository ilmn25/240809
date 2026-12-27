using UnityEngine;

/// <summary>Ballistic launch solutions shared by every arcing projectile.</summary>
public static class Ballistics
{
    private const float MinDistance = 0.5f;
    private const float FallbackAngle = Mathf.PI / 4f;

    /// <summary>Velocity that lobs a projectile from <paramref name="origin"/> to land on
    /// <paramref name="destination"/> at <paramref name="speed"/> under <paramref name="gravity"/>.
    /// <paramref name="highArc"/> picks the steep solution that drops down onto the target
    /// instead of the flat one that skims straight at it.</summary>
    public static Vector3 Launch(Vector3 origin, Vector3 destination, float speed, float gravity, bool highArc = false)
    {
        Vector3 delta = destination - origin;
        Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
        float distance = horizontal.magnitude;
        if (distance < MinDistance) return delta.normalized * speed;

        float angle = SolveAngle(distance, delta.y, speed, gravity, highArc);
        return (horizontal / distance * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
    }

    /// <summary>Velocity launched towards <paramref name="destination"/> at a fixed elevation
    /// angle, for hand-tuned lobs that should not solve for the target.</summary>
    public static Vector3 LaunchAtAngle(Vector3 origin, Vector3 destination, float speed, float angleDegrees)
    {
        Vector3 horizontal = destination - origin;
        horizontal.y = 0f;
        Vector3 heading = horizontal.sqrMagnitude > 0.0001f ? horizontal.normalized : Vector3.right;
        float angle = angleDegrees * Mathf.Deg2Rad;
        return (heading * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed;
    }

    /// <summary>Elevation in radians that carries a projectile of the given speed across
    /// <paramref name="distance"/> horizontally and <paramref name="height"/> vertically under
    /// <paramref name="gravity"/>; falls back to 45° when the target is out of range.</summary>
    public static float SolveAngle(float distance, float height, float speed, float gravity, bool highArc = false)
    {
        float g = Mathf.Abs(gravity);
        float speedSqr = speed * speed;
        float discriminant = speedSqr * speedSqr - g * (g * distance * distance + 2f * height * speedSqr);
        if (discriminant < 0f) return FallbackAngle;
        float root = Mathf.Sqrt(discriminant);
        return Mathf.Atan((highArc ? speedSqr + root : speedSqr - root) / (g * distance));
    }
}
