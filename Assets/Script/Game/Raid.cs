using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public enum MobDifficulty { Normal = 0, Peaceful = 1, Overwhelming = 2 }

public static class Raid
{
    static Raid() => EnemyInfo.Killed += OnEnemyKilled;

    private const float RoamerInterval = 2.5f;
    private const int RoamerAttempts = 3;
    private const float PassiveRarity = 0.1f;
    private const int FriendlyCap = 36;
    private const int FriendlyCapPerPlayer = 5;

    private const float BaseCooldown = 60f;
    private const float DuskTime = 15f;
    private const float BaseSpawnInterval = 1.6f;
    private const float SpawnIntervalStep = 0.04f;
    private const float MinSpawnInterval = 0.35f;
    private const int BaseQuota = 8;
    private const int QuotaStep = 4;
    private const int BaseAliveCap = 5;
    private const int MaxAliveCap = 24;
    private const float WaveEaseFactor = 3f;
    private const int WaveStartAliveCap = 1;
    private const int BarCells = 12;
    private const float WaveSpawnMin = 12f;
    private const float MaxSpawnHeightDelta = 10f;
    private const float DungeonSpawnMin = 8f;
    private const float DungeonSpawnMax = 22f;
    
    private const string Red = "#EF5350";
    private const string Dim = "#9AA0A6";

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

    private static readonly Pool Roamers = PoolOf(
        (ID.Sheep, 1f), (ID.Crow, 0.25f), (ID.Pigeon, 0.2f));

    private static readonly Dictionary<BiomeType, Pool> BiomeRoamers = new()
    {
        [BiomeType.Grass] = PoolOf((ID.Sheep, 1f), (ID.Crow, 0.25f)),
        [BiomeType.Forest] = PoolOf((ID.Hen, 1f), (ID.Rooster, 1f), (ID.Chick, 1f), (ID.Crow, 0.5f)),
    };

    private static readonly Pool[] WavePools =
    {
        PoolOf((ID.Thrall, 1f), (ID.Slime, 0.7f)),
        PoolOf((ID.Scavenger, 1f), (ID.ScavengerArcher, 0.6f), (ID.Slime, 0.5f), (ID.Spider, 0.4f)),
        PoolOf((ID.Watchdog, 1f), (ID.Bear, 0.8f), (ID.Harpy, 0.6f), (ID.Viper, 0.4f), (ID.Spider, 0.4f)),
        PoolOf((ID.Raider, 1f), (ID.RaiderGuard, 0.3f), (ID.Hornet, 0.5f), (ID.DemonEye, 0.4f), (ID.Slime, 0.4f)),
        PoolOf((ID.Congregant, 1f), (ID.Acolyte, 0.6f), (ID.Heretic, 0.6f), (ID.Cultist, 0.4f), (ID.Vampire, 0.3f), (ID.DemonEye, 0.3f)),
    };

    private static readonly string[][] RaidNames =
    {
        new[] { "Thrall Horde", "Shambling Tide" },
        new[] { "Scavenger Pack", "Ragged Hunt" },
        new[] { "Wild Hunt", "Beast Pack" },
        new[] { "Raider Host", "Iron Column" },
        new[] { "Black Congregation", "Cult of the Deep" },
    };

    private static readonly float WaveSpawnMax = Scene.RenderDistance;

    private static Save _world;
    private static WaveRules _rules;
    private static string _name;
    private static bool _started;
    private static bool _active;
    private static int _tier = -1;
    private static int _wave;
    private static int _kills;
    private static int _killsRequired;
    private static float _nextAmbientPulse;
    private static float _nextWaveSpawn;
    private static float _breakRemaining;
    private static int _lightStage;
    private static readonly List<Info> _caches = new();

    private static float Cooldown => BaseCooldown * Save.Inst.dayLength.Scale();

    public static int Wave => _wave;

    public static void SkipCooldown(float seconds) =>
        _breakRemaining = Mathf.Max(0f, _breakRemaining - seconds);

    public static void Update()
    {
        if (!Helper.IsHost() || Main.CreativeMode || Save.Inst == null) return;
        TrackWorld();

        if (Time.time >= _nextAmbientPulse)
        {
            _nextAmbientPulse = Time.time + RoamerInterval;
            SpawnRoamers();
        }

        if (Save.Inst.difficulty == MobDifficulty.Peaceful) return;
        if (!_started)
        {
            _started = true;
            _breakRemaining = Cooldown;
            BarkModule.Notify("A raid gathers...", BarkModule.RaidWarnColor);
            Audio.PlaySFX(SfxID.Notification);
        }

        UpdateCycle();
    }

    public static string GetHudText()
    {
        if (!_started) return "";
        if (Save.Inst.difficulty == MobDifficulty.Peaceful) return "";
        return ActiveText();
    }

    private static void TrackWorld()
    {
        if (Save.Inst == _world) return;
        _world = Save.Inst;
        _started = false;
        _active = false;
        _wave = 0;
        _kills = 0;
        _killsRequired = 0;
        _tier = -1;
        _name = null;
        _breakRemaining = 0f;
        _lightStage = -1;
        _caches.Clear();
    }

    private static void BeginRaid()
    {
        ClearUpgradeCaches();
        _active = true;
        _lightStage = 3;
        _wave++;
        _kills = 0;
        _rules = RulesForWave(_wave);
        _killsRequired = _rules.Quota;
        _nextWaveSpawn = Time.time + EasedInterval(_rules, 0);

        int tier = TierOf(_wave);
        if (tier != _tier)
        {
            _tier = tier;
            _name = RaidNames[tier][Random.Range(0, RaidNames[tier].Length)];
            BarkModule.Notify($"The {_name} rises...", BarkModule.RaidWarnColor);
        }

        Environment.BeginRaidNight();
        BarkModule.Notify($"Wave {_wave} begins.", BarkModule.RaidWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void EndRaid()
    {
        _active = false;
        _breakRemaining = Cooldown;
        Environment.NextDay();
        SpawnUpgradeCache();
        BarkModule.Notify($"Wave {_wave} cleared.", BarkModule.RaidWarnColor);
    }

    private static void UpdateCycle()
    {
        if (_active)
        {
            if (_kills < _killsRequired) TrySpawnWaveMob();
            else if (!AnyRaidEnemiesAlive()) EndRaid();
            return;
        }

        _breakRemaining -= Time.deltaTime;
        ApplyIntermissionLighting();
        if (_breakRemaining <= 0f) BeginRaid();
    }

    private static void ApplyIntermissionLighting()
    {
        int stage = _breakRemaining <= DuskTime ? 2 : 1;
        if (stage == _lightStage) return;
        _lightStage = stage;

        if (stage == 1)
        {
            Environment.SetRaidDay();
            return;
        }

        Environment.SetRaidSunset();
        BarkModule.Notify("The sun's going down. I should get ready...", BarkModule.RaidWarnColor);
    }

    private static void TrySpawnWaveMob()
    {
        if (Time.time < _nextWaveSpawn) return;

        List<PlayerInfo> ready = ReadyPlayers();
        if (ready.Count == 0) return;

        PlayerInfo player = ready[Random.Range(0, ready.Count)];
        Vector3 playerPos = player.Machine.transform.position;
        int alive = CountEnemiesNear(playerPos, Scene.RenderDistance);
        if (alive >= EasedAliveCap(_rules, _kills)) return;
        if (_kills + alive >= _killsRequired) return;

        _nextWaveSpawn = Time.time + EasedInterval(_rules, _kills);
        SpawnWaveMob(player, playerPos);
    }

    private static float WaveProgress(WaveRules rules, int kills) =>
        Mathf.Clamp01(kills / (float)rules.Quota);

    private static float EasedInterval(WaveRules rules, int kills) =>
        rules.Interval * Mathf.Lerp(WaveEaseFactor, 1f, WaveProgress(rules, kills));

    private static int EasedAliveCap(WaveRules rules, int kills) =>
        Mathf.RoundToInt(Mathf.Lerp(WaveStartAliveCap, rules.AliveCap, WaveProgress(rules, kills)));

    private static bool AnyRaidEnemiesAlive()
    {
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true })
                return true;
        return false;
    }

    private static void OnEnemyKilled(ID id)
    {
        if (!_active || _kills >= _killsRequired) return;
        if (_rules.Mobs.Any(mob => mob.id == id)) _kills++;
    }

    private static void SpawnWaveMob(PlayerInfo player, Vector3 playerPos)
    {
        if (!TryWaveSpawnPoint(playerPos, out Vector3Int position)) return;

        EnemyInfo enemy = (EnemyInfo)Entity.Spawn(PickWeighted(_rules.Mobs), position);
        enemy.Relentless = true;
        enemy.Target = player;
    }

    private static bool TryWaveSpawnPoint(Vector3 playerPos, out Vector3Int position)
    {
        if (Save.Inst.current != GenType.Dungeon)
            return TryFindSpawnPoint(playerPos, out position);

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(DungeonSpawnMin, DungeonSpawnMax);
        Vector3Int near = Vector3Int.FloorToInt(
            playerPos + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance);
        return NavMap.TryFindOpenSpot(near, 6, out position);
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        int quota = Mathf.RoundToInt((BaseQuota + QuotaStep * Mathf.Sqrt(wave - 1)) * scale);
        float interval = Mathf.Max(MinSpawnInterval, BaseSpawnInterval - SpawnIntervalStep * (wave - 1)) / scale;
        int aliveCap = Mathf.Min(MaxAliveCap, BaseAliveCap + wave / 3);
        return new WaveRules(quota, interval, aliveCap, CompositionFor(wave));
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
        Pool pool = PoolOf();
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
        if (!Helper.IsHost()) return;
        List<PlayerInfo> ready = ReadyPlayers();
        if (ready.Count == 0) return;
        Vector3 origin = ready[Random.Range(0, ready.Count)].Machine.transform.position;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 point = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Random.Range(4f, 9f);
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
        if (!Helper.IsHost()) return;
        foreach (Info cache in _caches)
            if (cache.Machine != null && !cache.Destroyed) cache.Destroy();
        _caches.Clear();
    }

    private static List<PlayerInfo> ReadyPlayers() =>
        Save.Inst.players.FindAll(p => !p.Destroyed && p.Machine != null && p.controllerId != -1);

    private static void SpawnRoamers()
    {
        foreach (PlayerInfo player in ReadyPlayers())
        {
            Vector3 playerPos = player.Machine.transform.position;
            for (int i = 0; i < RoamerAttempts; i++) TrySpawnRoamer(playerPos);
        }
    }

    private static void TrySpawnRoamer(Vector3 playerPos)
    {
        if (Random.value < PassiveRarity) return;
        if (FriendlyBudgetSpent(playerPos)) return;

        BiomeType biome = GenHelpBiome.GetBiomeType(
            Mathf.RoundToInt(playerPos.x), Mathf.RoundToInt(playerPos.z));

        Pool pool = BiomeRoamers.TryGetValue(biome, out Pool byBiome) ? byBiome : Roamers;
        if (!TryFindSpawnPoint(playerPos, out Vector3Int position)) return;

        ID id = PickWeighted(pool);
        for (int i = GroupSize(id); i > 0; i--)
            Entity.Spawn(id, position);
    }

    private static int CountEnemiesNear(Vector3 near, float radius)
    {
        float radiusSqr = radius * radius;
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int count = 0;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo && (active[i].transform.position - near).sqrMagnitude <= radiusSqr)
                count++;
        return count;
    }

    private static bool FriendlyBudgetSpent(Vector3 playerPos)
    {
        if (CountHarmless(playerPos, Scene.LogicDistance) >= FriendlyCapPerPlayer) return true;
        int cap = Mathf.Min(FriendlyCap, Mathf.Max(1, Save.Inst.players.Count) * FriendlyCapPerPlayer);
        return CountHarmless() >= cap;
    }

    private static int CountHarmless(Vector3 near = default, float radius = 0f)
    {
        float radiusSqr = radius * radius;
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int count = 0;
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i].Info is not MobInfo mob || !IsHarmless(mob.id)) continue;
            if (radius > 0f && (active[i].transform.position - near).sqrMagnitude > radiusSqr) continue;
            count++;
        }
        return count;
    }

    private static bool TryFindSpawnPoint(Vector3 origin, out Vector3Int position)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        position = Vector3Int.FloorToInt(origin +
            new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) *
            Random.Range(WaveSpawnMin, WaveSpawnMax));
        if (!NavMap.TryFindSurface(ref position)) return false;

        return Mathf.Abs(position.y - origin.y) <= MaxSpawnHeightDelta;
    }

    private static int GroupSize(ID id) => id switch
    {
        ID.Sheep => Random.Range(2, 5),
        ID.Crow => Random.Range(3, 6),
        _ => 1,
    };

    private static bool IsHarmless(ID id) =>
        id is ID.Sheep or ID.Hen or ID.Rooster or ID.Chick or ID.Crow or ID.Pigeon;

    private static string ActiveText()
    {
        if (!_active)
            return _wave == 0
                ? $"<color={Red}>RAID</color>\n" +
                  $"<color={Dim}>The raid arrives in {Mathf.CeilToInt(_breakRemaining)}s</color>"
                : $"<color={Red}>RAID</color>\n" +
                  $"<color={Dim}>Wave {_wave} cleared. Next raid in {Mathf.CeilToInt(_breakRemaining)}s</color>";

        return $"<color={Red}>RAID: {_name}</color>  Wave {_wave}\n" +
               $"<color={Red}>{Bar()}</color> <color={Dim}>{_killsRequired - _kills} left</color>";
    }

    private static string Bar()
    {
        int filled = Mathf.RoundToInt(BarCells * (float)_kills / _killsRequired);
        return "[" + new string('=', filled) + new string('-', BarCells - filled) + "]";
    }

    private static Pool PoolOf(params (ID id, float weight)[] entries) => entries.ToList();

    private static ID PickWeighted(Pool pool)
    {
        float roll = Random.value * pool.Sum(e => e.weight);
        foreach (var (id, weight) in pool)
            if ((roll -= weight) <= 0f) return id;
        return pool[^1].id;
    }
}
