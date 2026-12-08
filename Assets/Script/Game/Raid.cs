using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public enum MobDifficulty { Normal = 0, Peaceful = 1, Overwhelming = 2 }

public static class Raid
{
    static Raid()
    {
        EnemyInfo.Killed += OnEnemyKilled;
        Save.Changed += Reset;
        Reset();
    }

    private const float BaseCooldown = 60f;
    private const float BaseSpawnInterval = 1.6f;
    private const float SpawnIntervalStep = 0.04f;
    private const float MinSpawnInterval = 0.35f;
    private const int BaseQuota = 8;
    private const int QuotaStep = 4;
    private const float StrayDistance = 128f;

    private static readonly (int Start, string Name, Pool Mobs)[] Tiers =
    {
        (1, "Thrall Horde", WeightedPool.Of((ID.Thrall, 1f))),
        (3, "Scavenger Pack", WeightedPool.Of((ID.Scavenger, 1f), (ID.ScavengerArcher, 0.6f))),
        (7, "Wild Hunt", WeightedPool.Of((ID.Watchdog, 1f), (ID.Bear, 0.8f))),
        (13, "Raider Host", WeightedPool.Of((ID.Raider, 1f), (ID.RaiderGuard, 0.3f))),
        (21, "Black Congregation", WeightedPool.Of((ID.Congregant, 1f), (ID.Acolyte, 0.6f), (ID.Heretic, 0.6f))),
    };

    private static string _name;
    private static bool _active;
    private static int _tier = -1;
    private static int _wave;
    private static int _kills;
    private static int _spawned;
    private static float _nextSpawn;
    private static float _breakLeft;
    private static Info _cache;

    internal static bool Active => _active;
    internal static string Name => _name;
    internal static int Wave => _wave;
    internal static int Kills => _kills;
    internal static float BreakLeft => _breakLeft;
    internal static bool Visible =>
        (_active || _breakLeft > 0f) && Save.Inst != null && Save.Inst.difficulty != MobDifficulty.Peaceful;

    internal static int Quota =>
        Mathf.RoundToInt((BaseQuota + QuotaStep * Mathf.Sqrt(_wave - 1)) * DifficultyScale);

    internal static float Cooldown => BaseCooldown * Save.Inst.dayLength.Scale();    private static float DifficultyScale => Save.Inst.difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
    private static float SpawnInterval =>
        Mathf.Max(MinSpawnInterval, BaseSpawnInterval - SpawnIntervalStep * (_wave - 1)) / DifficultyScale;

    public static void Update()
    {
        if (!Helper.IsHost() || Main.CreativeMode || Save.Inst == null) return;

        if (Save.Inst.difficulty == MobDifficulty.Peaceful) return;

        if (_active)
        {
            if (_kills < Quota) TrySpawnWaveMob();
            else EndWave();
            return;
        }

        _breakLeft -= Time.deltaTime;
        Environment.SetIntermission(_breakLeft);
        if (_breakLeft <= 0f) BeginWave();
    }

    private static void Reset()
    {
        _name = null;
        _active = false;
        _tier = -1;
        _wave = _kills = _spawned = 0;
        _breakLeft = Save.Inst != null ? Cooldown : 0f;
        _cache = null;
    }

    private static void BeginWave()
    {
        if (_cache != null && _cache.Machine != null && !_cache.Destroyed) _cache.Destroy();
        _cache = null;
        _active = true;
        _wave++;
        _kills = _spawned = 0;
        _nextSpawn = Time.time + SpawnInterval;

        int tier = TierOf(_wave);
        if (tier != _tier)
        {
            _tier = tier;
            _name = Tiers[tier].Name;
            BarkModule.Notify($"The {_name} rises...", BarkModule.RaidWarnColor);
        }

        Environment.BeginNight();
        BarkModule.Notify($"Wave {_wave} begins.", BarkModule.RaidWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void EndWave()
    {
        _active = false;
        _breakLeft = Cooldown;
        SpawnCache();
        BarkModule.Notify($"Wave {_wave} cleared.", BarkModule.RaidWarnColor);
    }

    private static void TrySpawnWaveMob()
    {
        if (Time.time < _nextSpawn) return;
        _nextSpawn = Time.time + SpawnInterval;

        if (EntityDynamicLoad.DespawnFarthestStray(StrayDistance)) _spawned--;
        if (_spawned >= Quota) return;

        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return;

        _spawned++;
        EnemyInfo enemy = (EnemyInfo)Entity.Spawn(
            WeightedPool.Pick(WavePool()), EntityDynamicLoad.DropPoint(player.Machine.transform.position));
        enemy.Relentless = true;
        enemy.Target = player;
    }

    private static void OnEnemyKilled(EnemyInfo enemy)
    {
        if (_active && enemy.Relentless && _kills < Quota) _kills++;
    }

    private static Pool WavePool()
    {
        int tier = TierOf(_wave);
        if (tier == 0) return Tiers[0].Mobs;

        int start = Tiers[tier].Start;
        int end = tier < Tiers.Length - 1 ? Tiers[tier + 1].Start : start + 16;
        float progress = Mathf.Clamp01((_wave - start) / (float)(end - start));
        return Random.value < Mathf.Lerp(0.15f, 0.85f, progress) ? Tiers[tier].Mobs : Tiers[tier - 1].Mobs;
    }

    private static int TierOf(int wave)
    {
        int tier = 0;
        for (int i = 1; i < Tiers.Length; i++)
            if (wave >= Tiers[i].Start) tier = i;
        return tier;
    }

    private static void SpawnCache()
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return;

        Vector3 origin = player.Machine.transform.position;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 point = origin +
                new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(4f, 9f);
            Vector3Int cell = Vector3Int.FloorToInt(point);
            if (!NavMap.TryFindSurface(ref cell) || Mathf.Abs(cell.y - origin.y) > 3) continue;

            _cache = Entity.Spawn(ID.UpgradeCache, cell);
            if (_cache != null) return;
        }
    }
}
