using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public enum MobDifficulty { Normal = 0, Peaceful = 1, Overwhelming = 2 }

public static class Raid
{
    static Raid() => EnemyInfo.Killed += OnEnemyKilled;

    private const float BaseSpawnInterval = 1.6f;
    private const int BaseQuota = 3;
    private const float WaveEaseFactor = 3f;
    private const float MinRampSeconds = 15f;
    private const float RampSecondsPerKill = 1.2f;
    private const int MaxPackSize = 4;
    private const float PackArc = 0.22f;
    private const int BossInterval = 5;
    private const int BossCacheCount = 3;
    private const float PartyQuotaPerPlayer = 0.4f;
    private const float ImpatienceInterval = 7f;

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
        WeightedPool.Of((ID.Thrall, 1f), (ID.Slime, 0.7f), (ID.Risen, 0.5f)),
        WeightedPool.Of((ID.Scavenger, 1f), (ID.ScavengerArcher, 0.6f), (ID.SnareFlea, 0.5f), (ID.Slime, 0.5f), (ID.Spider, 0.4f), (ID.Bloater, 0.4f)),
        WeightedPool.Of((ID.Watchdog, 1f), (ID.Bear, 0.8f), (ID.Harpy, 0.6f), (ID.SnareFlea, 0.4f), (ID.Viper, 0.4f), (ID.Spider, 0.4f), (ID.GraveWorm, 0.4f)),
        WeightedPool.Of((ID.Raider, 1f), (ID.RaiderGuard, 0.3f), (ID.Hornet, 0.5f), (ID.DemonEye, 0.4f), (ID.Slime, 0.4f), (ID.Bloater, 0.5f), (ID.GraveWorm, 0.5f), (ID.Risen, 0.5f), (ID.Visitor, 0.2f)),
        WeightedPool.Of((ID.Congregant, 1f), (ID.Acolyte, 0.6f), (ID.Heretic, 0.6f), (ID.Cultist, 0.4f), (ID.Vampire, 0.3f), (ID.DemonEye, 0.3f), (ID.Bloater, 0.7f), (ID.GraveWorm, 0.7f), (ID.Risen, 0.7f)),
    };

    private static readonly Pool Bosses = WeightedPool.Of((ID.Bael, 1f), (ID.Cyclops, 1f), (ID.SegmentedWorm, 1f));

    private static readonly string[][] RaidNames =
    {
        new[] { "Slime Tide", "Shambling Tide" },
        new[] { "Scavenger Pack", "Ragged Hunt" },
        new[] { "Wild Hunt", "Beast Pack" },
        new[] { "Raider Host", "Iron Column" },
        new[] { "Black Congregation", "Cult of the Deep" },
    };

    private static CoroutineTask _run;
    private static WaveRules _waveRules;
    private static string _name;
    private static bool _active;
    private static int _kills;
    private static int _spawned;
    private static int _bonusQuota;
    private static float _lastKillTime;
    private static readonly List<Info> _caches = new();

    public static int Wave => Save.Inst != null ? Save.Inst.wave : 0;
    internal static bool Active => _active;
    internal static string Name => _name;
    internal static int Kills => _kills;
    internal static int Quota => _waveRules.Quota + _bonusQuota;
    internal static bool Visible =>
        Save.Inst != null && Save.Inst.difficulty != MobDifficulty.Peaceful &&
        (_active || Environment.NightCountdown > 0f);

    private static bool RaidsDisabled =>
        Main.CreativeMode || Save.Inst.difficulty == MobDifficulty.Peaceful;

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null || (_run != null && _run.Running)) return;
        _active = false;
        _kills = 0;
        _spawned = 0;
        _bonusQuota = 0;
        _name = null;
        _caches.Clear();

        if (!RaidsDisabled)
        {
            BarkModule.Notify("They'll be back tonight. I'd best be ready.", BarkModule.RaidWarnColor);
            Audio.PlaySFX(SfxID.Notification);
        }

        _run = new CoroutineTask(Run(Save.Inst));
    }

    private static IEnumerator Run(Save world)
    {
        while (Save.Inst == world && Helper.IsHost())
        {
            if (RaidsDisabled || Main.SceneMode != SceneMode.Game)
            {
                _active = false;
                EntityDynamicLoad.DespawnRaiders();
                yield return null;
                continue;
            }

            if (!Environment.IsNight(Save.Inst.weather))
            {
                yield return null;
                continue;
            }

            BeginRaid();
            yield return WaveLoop(world);
            if (Save.Inst != world || !Helper.IsHost() || RaidsDisabled) continue;

            EndRaid();
            while (Environment.IsNight(Save.Inst.weather))
            {
                if (Save.Inst != world || !Helper.IsHost()) yield break;
                yield return null;
            }
        }
    }

    private static IEnumerator WaveLoop(Save world)
    {
        float elapsed = 0f;
        float nextSpawn = SpawnIntervalAt(_waveRules, 0f);
        while (_kills < Quota)
        {
            if (!Helper.IsHost() || Save.Inst != world || RaidsDisabled) yield break;

            elapsed += Time.deltaTime;
            if (elapsed >= nextSpawn && TrySpawnPack(elapsed))
                nextSpawn = elapsed + SpawnIntervalAt(_waveRules, elapsed);
            if (_spawned >= Quota && Time.time - _lastKillTime >= ImpatienceInterval)
            {
                _lastKillTime = Time.time;
                _bonusQuota++;
                BarkModule.Notify("The gods are growing impatient.", BarkModule.RaidWarnColor);
            }
            yield return null;
        }

        EntityDynamicLoad.DespawnRaiders();
    }

    private static void BeginRaid()
    {
        ClearUpgradeCaches();
        _active = true;
        Save.Inst.wave++;
        _kills = 0;
        _spawned = 0;
        _bonusQuota = 0;
        _lastKillTime = Time.time;
        _waveRules = RulesForWave(Wave);

        int tier = TierOf(Wave);
        if (Wave == 1 || tier != TierOf(Wave - 1))
        {
            _name = RaidNames[tier][Random.Range(0, RaidNames[tier].Length)];
            BarkModule.Notify($"It's the {_name}!", BarkModule.RaidWarnColor);
        }

        BarkModule.Notify($"They're coming!", BarkModule.RaidWarnColor);
        if (IsBossWave(Wave))
            BarkModule.Notify("Something big is leading them...", BarkModule.RaidWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void EndRaid()
    {
        _active = false;
        int caches = IsBossWave(Wave) ? BossCacheCount : 1;
        for (int i = 0; i < caches; i++) SpawnUpgradeCache();
        BarkModule.Notify($"Wave {Wave} down. We held.", BarkModule.RaidWarnColor);
    }

    private static bool TrySpawnPack(float elapsed)
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return false;

        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int alive = 0;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true })
                alive++;

        int cap = Mathf.RoundToInt(Mathf.Lerp(1f, _waveRules.AliveCap,
            Mathf.Clamp01(elapsed / Mathf.Max(MinRampSeconds, _waveRules.Quota * RampSecondsPerKill))));
        int room = Mathf.Min(cap, Quota - _kills) - alive;
        if (room <= 0) return false;

        int pack = Mathf.Min(MaxPackSize, 1 + Wave / 4);
        SpawnPack(player, Mathf.Min(pack, room));
        return true;
    }

    private static float SpawnIntervalAt(WaveRules rules, float elapsed) =>
        rules.Interval * Mathf.Lerp(WaveEaseFactor, 1f,
            Mathf.Clamp01(elapsed / Mathf.Max(MinRampSeconds, rules.Quota * RampSecondsPerKill)));

    private static bool IsBossWave(int wave) => wave % BossInterval == 0;

    private static void OnEnemyKilled(EnemyInfo enemy)
    {
        if (!_active || !enemy.Relentless || _kills >= Quota) return;
        _kills++;
        _lastKillTime = Time.time;
    }

    private static void SpawnPack(PlayerInfo player, int count)
    {
        _spawned += count;
        float center = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            ID id = WeightedPool.Pick(_waveRules.Mobs);
            float angle = center + (i - (count - 1) * 0.5f) * PackArc;
            RaidArchetypes.Spawn(id, player, angle);
        }
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        float party = 1f + PartyQuotaPerPlayer * Mathf.Max(0, Save.Inst.PlayerCount - 1);
        int quota = Mathf.RoundToInt(BaseQuota * (1f + 0.45f * Mathf.Sqrt(wave - 1)) * scale * party);
        if (IsBossWave(wave)) return new WaveRules(1, BaseSpawnInterval, 1, Bosses);

        float interval = BaseSpawnInterval * Mathf.Sqrt(BaseQuota / (float)quota);

        int tier = TierOf(wave);
        Pool mobs = WavePools[tier];
        if (wave == 1) return new WaveRules(quota, interval, quota / 2, WeightedPool.Of((ID.Slime, 1f)));
        if (tier > 0)
        {
            int start = TierStartWave(tier);
            int end = tier < WavePools.Length - 1 ? TierStartWave(tier + 1) : start + 16;
            float progress = Mathf.Clamp01((wave - start) / (float)(end - start));
            float newWeight = Mathf.Lerp(0.15f, 0.85f, progress);
            mobs = WeightedPool.Of();
            foreach (var (id, weight) in WavePools[tier - 1]) mobs.Add((id, weight * (1f - newWeight)));
            foreach (var (id, weight) in WavePools[tier]) mobs.Add((id, weight * newWeight));
        }
        return new WaveRules(quota, interval, quota / 2, mobs);
    }

    private static int TierStartWave(int tier) => tier switch
    {
        0 => 1,
        1 => 5,
        2 => 11,
        3 => 19,
        _ => 29,
    };

    private static int TierOf(int wave)
    {
        if (wave <= 4) return 0;
        if (wave <= 10) return 1;
        if (wave <= 18) return 2;
        if (wave <= 28) return 3;
        return 4;
    }

    private static void SpawnUpgradeCache()
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return;

        Vector3 origin = player.Machine.transform.position;
        int floor = Mathf.FloorToInt(origin.y);
        for (int attempt = 0; attempt < 16; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 point = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(4f, 9f);
            Vector3Int cell = Vector3Int.FloorToInt(point);
            if (!NavMap.TryFindSurface(ref cell)) continue;
            if (Mathf.Abs(cell.y - floor) > 1) continue;
            if (NavMap.IsBlocked(new Vector3(cell.x + 0.5f, cell.y, cell.z + 0.5f))) continue;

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

}
