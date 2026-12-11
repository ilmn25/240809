using UnityEngine;

public static class Wind
{
    private const float ItemForce = 22f;
    private const float EntityForce = 65f;
    private const float SwayAngle = 7f;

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

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null || !Active) return;
        float dt = Helper.GetDeltaTime() * Gust;
        Vector3 direction = Direction;
        PushItems(direction, ItemForce * dt);
        PushEntities(direction, EntityForce * dt);
    }

    private static void PushItems(Vector3 direction, float force)
    {
        foreach (EntityMachine machine in EntityItemLoad.ActiveEntities)
        {
            Info info = machine?.Info;
            if (info is not ItemInfo item || !item.IsInRenderRange || !item.CanPickUp) continue;
            item.Velocity += direction * force;
        }
    }

    private static void PushEntities(Vector3 direction, float force)
    {
        foreach (EntityMachine machine in EntityDynamicLoad.ActiveEntities)
        {
            Info info = machine?.Info;
            if (info is not DynamicInfo mob || !mob.IsInRenderRange) continue;
            if (mob is PlayerInfo || mob.Health <= 0) continue;
            mob.Velocity += direction * force;
        }
    }

    public static float LeanAt(Vector3 position)
    {
        if (!Active) return 0f;
        if (_cachedFrame != Time.frameCount)
        {
            _cachedFrame = Time.frameCount;
            Camera camera = Camera.main;
            _screenSide = camera == null ? 1f : Vector3.Dot(Direction, camera.transform.right);
        }
        float phase = Mathf.PerlinNoise(position.x * 0.7f + position.z * 0.4f, Time.time * 1.6f);
        return (phase * 2f - 1f) * SwayAngle * Gust * _screenSide;
    }
}
