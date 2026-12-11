using UnityEngine;
using Random = UnityEngine.Random;

public class MaggotEggMachine : MobMachine
{
    private const float SpawnInterval = 4f;
    private const int MaxMaggots = 3;
    private const float MaggotRadius = 10f;

    private float _spawnTimer;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 12,
            DistAttack = 0,
            DistAlert = 0,
            DistDisengage = 0,
            DistRoam = 0,
            SpeedGround = 0,
            SpeedAir = 0,
            CharSprite = ID.Egg,
        };
    }

    public override void OnStart()
    {
        AddModule(new SpriteOrbitModule());
        AddModule(new MobSpriteCullModule());
        Info.Sprite.localPosition = Vector3.zero;
        SnapToSurface();
        _spawnTimer = SpawnInterval;
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost()) return;

        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer > 0f) return;
        _spawnTimer = SpawnInterval;

        if (EntityScan.Count(transform.position, MaggotRadius, info => info.id == ID.Maggot) >= MaxMaggots)
            return;

        Vector3Int origin = Vector3Int.FloorToInt(transform.position) +
            new Vector3Int(Random.Range(-1, 2), 0, Random.Range(-1, 2));
        if (!NavMap.TryFindOpenSpot(origin, 3, out Vector3Int cell)) return;

        Entity.Spawn(ID.Maggot, cell);
        Particle.Create(transform.position, Particles.HitDust, false);
    }
}
