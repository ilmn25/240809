using UnityEngine;

public static class Wind
{
    private const float ItemForce = 16f;
    private const float ItemMaxDrift = 2.5f;
    private const float EntityForce = 3f;
    private const float CalmSwayAngle = 1.5f;
    private const float GaleSwayAngle = 6f;

    private static int _cachedFrame = -1;
    private static float _screenSide;

    public static bool Active => Weather.Wind;

    public static Vector3 Direction
    {
        get
        {
            float radians = (Save.Inst?.windDirection ?? 0f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
        }
    }

    public static float Gust => 0.65f + 0.35f * Mathf.Sin(Time.time * 0.9f);

    public static Vector3 PushVelocity => Active ? Direction * (EntityForce * Gust) : Vector3.zero;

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
        float phase = Mathf.Sin(Time.time * 1.4f + position.x * 0.7f + position.z * 0.4f);
        if (!Active) return phase * CalmSwayAngle;
        if (_cachedFrame != Time.frameCount)
        {
            _cachedFrame = Time.frameCount;
            Camera camera = Camera.main;
            _screenSide = camera == null ? 1f : Vector3.Dot(Direction, camera.transform.right);
        }
        return phase * GaleSwayAngle * Gust * _screenSide;
    }
}
