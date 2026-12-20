using UnityEngine;

public static class Wind
{
    private const float ItemForce = 16f;
    private const float ItemMaxDrift = 2.5f;
    private const float EntityForce = 1.2f;
    private const float StrongWindEntityForce = 3f;
    private const float HeadwindPenalty = 0.15f;
    private const float StrongWindHeadwindPenalty = 0.4f;
    private const float CalmSwayAngle = 2.5f;
    private const float SwaySpeed = 1.6f;
    private const float WindySwayAngle = 4f;
    private const float WindySwayLean = 22f;
    private const float StrongWindSwayScale = 2.5f;
    private const float StrongWindParticleScale = 1.5f;
    private const float MinScreenSide = 0.35f;
    private const float WindyTextDrift = 0.7f;

    private static int _cachedFrame = -1;
    private static float _screenSide;

    public static bool Active => Weather.Wind;
    public static bool StrongWind => Weather.StrongWind;
    public static float ParticleScale => StrongWind ? StrongWindParticleScale : 1f;

    public static Vector3 Direction
    {
        get
        {
            float radians = (Save.Inst?.windDirection ?? 0f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
        }
    }

    public static float Gust =>
        Mathf.Clamp01(0.6f + 0.25f * Mathf.Sin(Time.time * 0.9f) + 0.15f * Mathf.Sin(Time.time * 2.3f));

    public static Vector3 PushVelocity =>
        Active ? Direction * ((StrongWind ? StrongWindEntityForce : EntityForce) * Gust) : Vector3.zero;

    public static float SpeedScale(Vector3 direction)
    {
        if (!Active || direction.sqrMagnitude < 0.001f) return 1f;
        float headwind = Mathf.Clamp01(-Vector3.Dot(direction.normalized, Direction));
        return 1f - (StrongWind ? StrongWindHeadwindPenalty : HeadwindPenalty) * headwind * Gust;
    }

    public static Vector3 TextDrift(Vector3 position, float age)
    {
        float sway = Mathf.Sin(Time.time * 2.6f + position.x * 1.2f + position.z * 0.8f) * 0.12f * age;
        if (!Active) return new Vector3(sway, 0f, 0f);
        return Direction * (WindyTextDrift * Gust * Mathf.Min(age, 1.2f)) + new Vector3(sway, 0f, 0f);
    }

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null || !Active) return;
        PushItems(Direction, ItemForce * Helper.GetDeltaTime() * Gust);
    }

    private static void PushItems(Vector3 direction, float force)
    {
        foreach (EntityMachine machine in EntityItemLoad.ActiveEntities)
        {
            Info info = machine?.Info;
            if (info is not ItemInfo item || !item.IsInRenderRange || !item.CanPickUp) continue;
            float remaining = ItemMaxDrift - new Vector2(item.Velocity.x, item.Velocity.z).magnitude;
            if (remaining <= 0f) continue;
            item.Velocity += direction * Mathf.Min(force, remaining);
        }
    }

    public static float SwayAt(Vector3 position)
    {
        float sway = Mathf.Sin(Time.time * SwaySpeed + position.x * 0.35f + position.z * 0.2f);
        if (!Active) return sway * CalmSwayAngle;
        if (_cachedFrame != Time.frameCount)
        {
            _cachedFrame = Time.frameCount;
            Camera camera = Main.Camera;
            float side = camera == null ? 1f : Vector3.Dot(Direction, camera.transform.right);
            _screenSide = Mathf.Sign(side) * Mathf.Max(Mathf.Abs(side), MinScreenSide);
        }
        float scale = StrongWind ? StrongWindSwayScale : 1f;
        return -(WindySwayLean + sway * WindySwayAngle) * Gust * _screenSide * scale;
    }
}
