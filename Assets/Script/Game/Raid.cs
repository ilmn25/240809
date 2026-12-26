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
    private const int BaseQuota = 6;
    private const int BossInterval = 5;
    private const float PartyQuotaPerPlayer = 0.4f;
    private const float ImpatienceInterval = 14f;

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

    private static readonly (ID id, int difficulty)[] Enemies =
    {
        (ID.Thrall, 0), (ID.Risen, 1), (ID.Slime, 2), (ID.DemonEye, 3),
        (ID.Scavenger, 4), (ID.ScavengerArcher, 5), (ID.SnareFlea, 6), (ID.Spider, 7), (ID.Bloater, 8),
        (ID.Watchdog, 9), (ID.Harpy, 10), (ID.Bear, 11), (ID.Viper, 12), (ID.GraveWorm, 13),
        (ID.Hornet, 14), (ID.Raider, 15), (ID.RaiderGuard, 16), (ID.Visitor, 17),
        (ID.Congregant, 18), (ID.Acolyte, 19), (ID.Heretic, 20), (ID.Cultist, 21), (ID.Vampire, 22),
    };

    private const float DaysPerDifficulty = 1.5f;
    private const float CurrentShare = 0.8f;
    private const float EasierFalloff = 0.45f;
    private const float HarderFalloff = 0.75f;

    private static readonly Pool Bosses = WeightedPool.Of((ID.Bael, 1f), (ID.Cyclops, 1f), (ID.SegmentedWorm, 1f));

    private static readonly string[][] RaidNames =
    {
        new[] { "Thrall Tide", "Shambling Tide" },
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
            if (RaidsDisabled || !Main.InGameplay)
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
        int caches = IsBossWave(Wave) ? 3 : 1;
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

        int cap = Mathf.RoundToInt(Mathf.Lerp(1f, _waveRules.AliveCap, RampProgress(elapsed)));
        int room = Mathf.Min(cap, Quota - _kills) - alive;
        if (room <= 0) return false;

        int pack = Mathf.Min(4, 1 + Wave / 4);
        SpawnPack(player, Mathf.Min(pack, room));
        return true;
    }

    private static float RampProgress(float elapsed) =>
        Mathf.Clamp01(elapsed / 15f);

    private static float SpawnIntervalAt(WaveRules rules, float elapsed) =>
        rules.Interval * Mathf.Lerp(3f, 1f, RampProgress(elapsed));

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
        for (int i = 0; i < count; i++)
        {
            ID id = WeightedPool.Pick(_waveRules.Mobs);
            RaidArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        float party = 1f + PartyQuotaPerPlayer * Mathf.Max(0, Save.Inst.PlayerCount - 1);
        int quota = Mathf.RoundToInt(BaseQuota * (1f + 0.45f * Mathf.Sqrt(wave - 1)) * scale * party);
        if (IsBossWave(wave)) return new WaveRules(1, BaseSpawnInterval, 1, Bosses);

        float interval = BaseSpawnInterval * Mathf.Sqrt(BaseQuota / (float)quota);
        return new WaveRules(quota, interval, quota / 2, PoolForDay());
    }

    private static Pool PoolForDay()
    {
        float current = Mathf.Clamp((Save.Inst.day - 1) / DaysPerDifficulty, 0f, Enemies[^1].difficulty);
        Pool others = WeightedPool.Of();
        float tail = 0f;
        foreach (var (id, difficulty) in Enemies)
        {
            float delta = difficulty - current;
            if (Mathf.Abs(delta) < 1f) continue;
            float weight = Mathf.Pow(delta < 0f ? EasierFalloff : HarderFalloff, Mathf.Abs(delta));
            others.Add((id, weight));
            tail += weight;
        }

        Pool pool = WeightedPool.Of();
        foreach (var (id, difficulty) in Enemies)
            if (Mathf.Abs(difficulty - current) < 1f) pool.Add((id, 1f));
        if (tail <= 0f) return pool;
        float rest = CurrentShare < 1f ? (1f - CurrentShare) / tail : 0f;
        foreach (var (id, weight) in others) pool.Add((id, weight * rest));
        return pool;
    }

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
