using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public enum MobDifficulty { Normal = 0, Peaceful = 1, Overwhelming = 2 }

public static class Raid
{
    static Raid() => EnemyInfo.Killed += OnEnemyKilled;

    private const float BaseCooldown = 60f;
    private const float DuskTime = 15f;
    private const float BaseSpawnInterval = 1.6f;
    private const int BaseQuota = 8;
    private const float WaveEaseFactor = 3f;
    private const float MinRampSeconds = 15f;
    private const float RampSecondsPerKill = 1.2f;
    private const int MaxPackSize = 4;
    private const float PackArc = 0.22f;
    private const int BossInterval = 5;
    private const int BossCacheCount = 3;
    private const float StrayDistance = 128f;

    private readonly struct WaveRules
    {
        public readonly int Quota;
        public readonly float Interval;
        public readonly int AliveCap;
        public readonly Pool Mobs;

        public WaveRules(int quota, float interval, int aliveCap, Pool mobs)
        {
            Quota = quota;
            Interval = interval;
            AliveCap = aliveCap;
            Mobs = mobs;
        }
    }

    private static readonly Pool[] WavePools =
    {
        WeightedPool.Of((ID.Thrall, 1f), (ID.Slime, 0.7f)),
        WeightedPool.Of((ID.Scavenger, 1f), (ID.ScavengerArcher, 0.6f), (ID.SnareFlea, 0.5f), (ID.Slime, 0.5f), (ID.Spider, 0.4f)),
        WeightedPool.Of((ID.Watchdog, 1f), (ID.Bear, 0.8f), (ID.Harpy, 0.6f), (ID.SnareFlea, 0.4f), (ID.Viper, 0.4f), (ID.Spider, 0.4f)),
        WeightedPool.Of((ID.Raider, 1f), (ID.RaiderGuard, 0.3f), (ID.Hornet, 0.5f), (ID.DemonEye, 0.4f), (ID.Slime, 0.4f)),
        WeightedPool.Of((ID.Congregant, 1f), (ID.Acolyte, 0.6f), (ID.Heretic, 0.6f), (ID.Cultist, 0.4f), (ID.Vampire, 0.3f), (ID.DemonEye, 0.3f)),
    };

    private static readonly Pool Bosses = WeightedPool.Of((ID.Bael, 1f), (ID.Cyclops, 1f));

    private static readonly string[][] RaidNames =
    {
        new[] { "Thrall Horde", "Shambling Tide" },
        new[] { "Scavenger Pack", "Ragged Hunt" },
        new[] { "Wild Hunt", "Beast Pack" },
        new[] { "Raider Host", "Iron Column" },
        new[] { "Black Congregation", "Cult of the Deep" },
    };

    private static Save _world;
    private static WaveRules _waveRules;
    private static string _name;
    private static bool _active;
    private static int _wave;
    private static int _kills;
    private static float _breakRemaining;
    private static readonly List<Info> _caches = new();

    public static int Wave => _wave;
    internal static bool Active => _active;
    internal static string Name => _name;
    internal static int Kills => _kills;
    internal static int Quota => _waveRules.Quota;
    internal static float BreakLeft => _breakRemaining;
    internal static float Cooldown => BaseCooldown * Save.Inst.dayLength.Scale();
    internal static bool Visible =>
        Save.Inst != null && Save.Inst.difficulty != MobDifficulty.Peaceful && (_active || _breakRemaining > 0f);

    public static void SkipCooldown(float seconds) =>
        _breakRemaining = Mathf.Max(0f, _breakRemaining - seconds);

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null || Save.Inst == _world) return;
        _world = Save.Inst;
        _active = false;
        _wave = 0;
        _kills = 0;
        _name = null;
        _breakRemaining = 0f;
        _caches.Clear();

        if (Save.Inst.difficulty != MobDifficulty.Peaceful && !Main.CreativeMode)
        {
            BarkModule.Notify("A raid gathers...", BarkModule.RaidWarnColor);
            Audio.PlaySFX(SfxID.Notification);
        }

        _ = new CoroutineTask(Run(Save.Inst));
    }

    private static IEnumerator Run(Save world)
    {
        while (Save.Inst == world)
        {
            if (!Helper.IsHost() || Main.CreativeMode || Save.Inst.difficulty == MobDifficulty.Peaceful)
            {
                yield return null;
                continue;
            }

            yield return BreakLoop(world);
            if (Save.Inst != world || !Helper.IsHost()) yield break;

            BeginRaid();
            yield return WaveLoop(world);
            if (Save.Inst != world || !Helper.IsHost()) yield break;

            EndRaid();
        }
    }

    private static IEnumerator BreakLoop(Save world)
    {
        _breakRemaining = Cooldown;
        while (_breakRemaining > 0f)
        {
            if (!Helper.IsHost() || Save.Inst != world) yield break;
            if (Main.CreativeMode)
            {
                yield return null;
                continue;
            }

            _breakRemaining -= Time.deltaTime;
            ApplyIntermissionLighting();
            yield return null;
        }
        _breakRemaining = 0f;
    }

    private static IEnumerator WaveLoop(Save world)
    {
        float elapsed = 0f;
        float nextSpawn = SpawnIntervalAt(_waveRules, 0f);
        while (_kills < _waveRules.Quota)
        {
            if (!Helper.IsHost() || Save.Inst != world) yield break;
            if (Main.CreativeMode)
            {
                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= nextSpawn && TrySpawnPack(elapsed))
                nextSpawn = elapsed + SpawnIntervalAt(_waveRules, elapsed);
            yield return null;
        }

        while (AnyRaidEnemiesAlive())
        {
            if (!Helper.IsHost() || Save.Inst != world) yield break;
            EntityDynamicLoad.DespawnFarthestStray(StrayDistance);
            yield return null;
        }
    }

    private static void BeginRaid()
    {
        ClearUpgradeCaches();
        _active = true;
        _wave++;
        _kills = 0;
        _waveRules = RulesForWave(_wave);

        int tier = TierOf(_wave);
        if (_wave == 1 || tier != TierOf(_wave - 1))
        {
            _name = RaidNames[tier][Random.Range(0, RaidNames[tier].Length)];
            BarkModule.Notify($"The {_name} rises...", BarkModule.RaidWarnColor);
        }

        Environment.BeginNight();
        BarkModule.Notify($"Wave {_wave} begins.", BarkModule.RaidWarnColor);
        if (IsBossWave(_wave))
            BarkModule.Notify("A champion leads the raid...", BarkModule.RaidWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void EndRaid()
    {
        _active = false;
        Environment.NextDay();
        int caches = IsBossWave(_wave) ? BossCacheCount : 1;
        for (int i = 0; i < caches; i++) SpawnUpgradeCache();
        BarkModule.Notify($"Wave {_wave} cleared.", BarkModule.RaidWarnColor);
    }

    private static void ApplyIntermissionLighting()
    {
        if (_breakRemaining > DuskTime)
        {
            Environment.SetDayMood();
            return;
        }
        if (Save.Inst.weather == EnvironmentType.Sunset) return;

        Environment.SetSunset();
        BarkModule.Notify("The sun's going down. I should get ready...", BarkModule.RaidWarnColor);
    }

    private static bool TrySpawnPack(float elapsed)
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return false;

        Vector3 playerPos = player.Machine.transform.position;
        int alive = CountRaidEnemiesNear(playerPos, Scene.RenderDistance);
        int room = Mathf.Min(AliveCapAt(_waveRules, elapsed), _waveRules.Quota - _kills) - alive;
        if (room <= 0) return false;

        SpawnPack(player, playerPos, Mathf.Min(PackSize(_wave), room));
        return true;
    }

    private static float RampProgress(WaveRules rules, float elapsed) =>
        Mathf.Clamp01(elapsed / Mathf.Max(MinRampSeconds, rules.Quota * RampSecondsPerKill));

    private static float SpawnIntervalAt(WaveRules rules, float elapsed) =>
        rules.Interval * Mathf.Lerp(WaveEaseFactor, 1f, RampProgress(rules, elapsed));

    private static int AliveCapAt(WaveRules rules, float elapsed) =>
        Mathf.RoundToInt(Mathf.Lerp(1f, rules.AliveCap, RampProgress(rules, elapsed)));

    private static int PackSize(int wave) => Mathf.Min(MaxPackSize, 1 + wave / 4);

    private static bool IsBossWave(int wave) => wave % BossInterval == 0;

    private static bool AnyRaidEnemiesAlive()
    {
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true })
                return true;
        return false;
    }

    private static void OnEnemyKilled(EnemyInfo enemy)
    {
        if (_active && enemy.Relentrant && _kills < _waveRules.Quota) _kills++;
    }

    private static void SpawnPack(PlayerInfo player, Vector3 playerPos, int count)
    {
        ID id = WeightedPool.Pick(_waveRules.Mobs);
        float center = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float angle = center + (i - (count - 1) * 0.5f) * PackArc;
            ((EnemyInfo)Entity.Spawn(id, SpawnPlacement.OffScreen(playerPos, angle))).Hunt(player);
        }
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        int quota = Mathf.RoundToInt(BaseQuota * (1f + 0.5f * Mathf.Sqrt(wave - 1)) * scale);
        if (IsBossWave(wave)) return new WaveRules(1, BaseSpawnInterval, 1, Bosses);

        float interval = BaseSpawnInterval * Mathf.Sqrt(BaseQuota / (float)quota);
        return new WaveRules(quota, interval, quota / 2, CompositionFor(wave));
    }

    private static Pool CompositionFor(int wave)
    {
        int tier = TierOf(wave);
        if (tier == 0) return WavePools[0];

        float progress = TierProgress(wave, tier);
        float newWeight = Mathf.Lerp(0.15f, 0.85f, progress);
        return Blend(WavePools[tier - 1], 1f - newWeight, WavePools[tier], newWeight);
    }

    private static float TierProgress(int wave, int tier)
    {
        int start = TierStartWave(tier);
        int end = tier < WavePools.Length - 1 ? TierStartWave(tier + 1) : start + 16;
        return Mathf.Clamp01((wave - start) / (float)(end - start));
    }

    private static int TierStartWave(int tier) => tier switch
    {
        0 => 1,
        1 => 3,
        2 => 7,
        3 => 13,
        _ => 21,
    };

    private static Pool Blend(Pool from, float fromWeight, Pool to, float toWeight)
    {
        Pool pool = WeightedPool.Of();
        foreach (var (id, weight) in from) pool.Add((id, weight * fromWeight));
        foreach (var (id, weight) in to) pool.Add((id, weight * toWeight));
        return pool;
    }

    private static int TierOf(int wave)
    {
        if (wave <= 2) return 0;
        if (wave <= 6) return 1;
        if (wave <= 12) return 2;
        if (wave <= 20) return 3;
        return 4;
    }

    private static void SpawnUpgradeCache()
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return;

        Vector3 origin = player.Machine.transform.position;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 point = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(4f, 9f);
            Vector3Int cell = Vector3Int.FloorToInt(point);
            if (!NavMap.TryFindSurface(ref cell)) continue;
            if (Mathf.Abs(cell.y - origin.y) > 3) continue;

            Info cache = Entity.Spawn(ID.UpgradeCache, cell);
            if (cache == null) continue;
            _caches.Add(cache);
            return;
        }
    }

    private static void ClearUpgradeCaches()
    {
        foreach (Info cache in _caches)
            if (cache.Machine != null && !cache.Destroyed) cache.Destroy();
        _caches.Clear();
    }

    private static int CountRaidEnemiesNear(Vector3 near, float radius)
    {
        float radiusSqr = radius * radius;
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int count = 0;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true } &&
                (active[i].transform.position - near).sqrMagnitude <= radiusSqr)
                count++;
        return count;
    }
}
