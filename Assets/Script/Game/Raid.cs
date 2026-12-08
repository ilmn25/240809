using System.Collections;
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
    private const int FriendlyCapPerPlayer = 5;

    private const float BaseCooldown = 60f;
    private const float DuskTime = 15f;
    private const float BaseSpawnInterval = 1.6f;
    private const int BaseQuota = 8;
    private const float WaveEaseFactor = 3f;
    private const int BarCells = 12;
    private const float MinRampSeconds = 15f;
    private const float RampSecondsPerKill = 1.2f;
    private const int MaxPackSize = 4;
    private const float PackArc = 0.22f;
    private const int BossInterval = 5;
    private const int BossCacheCount = 3;
    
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
        PoolOf((ID.Scavenger, 1f), (ID.ScavengerArcher, 0.6f), (ID.SnareFlea, 0.5f), (ID.Slime, 0.5f), (ID.Spider, 0.4f)),
        PoolOf((ID.Watchdog, 1f), (ID.Bear, 0.8f), (ID.Harpy, 0.6f), (ID.SnareFlea, 0.4f), (ID.Viper, 0.4f), (ID.Spider, 0.4f)),
        PoolOf((ID.Raider, 1f), (ID.RaiderGuard, 0.3f), (ID.Hornet, 0.5f), (ID.DemonEye, 0.4f), (ID.Slime, 0.4f)),
        PoolOf((ID.Congregant, 1f), (ID.Acolyte, 0.6f), (ID.Heretic, 0.6f), (ID.Cultist, 0.4f), (ID.Vampire, 0.3f), (ID.DemonEye, 0.3f)),
    };

    private static readonly Pool Bosses = PoolOf((ID.Bael, 1f), (ID.Cyclops, 1f));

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

    private static float Cooldown => BaseCooldown * Save.Inst.dayLength.Scale();

    public static int Wave => _wave;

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
        _ = new CoroutineTask(RoamLoop(Save.Inst));
    }

    public static string GetHudText()
    {
        if (Save.Inst == null || Save.Inst.difficulty == MobDifficulty.Peaceful) return "";
        if (!_active && _breakRemaining <= 0f) return "";
        return ActiveText();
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

    private static IEnumerator RoamLoop(Save world)
    {
        while (Save.Inst == world)
        {
            yield return new WaitForSeconds(RoamerInterval);
            if (!Helper.IsHost() || Main.CreativeMode) continue;
            SpawnRoamers();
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
        List<PlayerInfo> ready = ReadyPlayers();
        if (ready.Count == 0) return false;

        PlayerInfo player = ready[Random.Range(0, ready.Count)];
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

    private static void OnEnemyKilled(ID id)
    {
        if (!_active || _kills >= _waveRules.Quota) return;
        if (_waveRules.Mobs.Any(mob => mob.id == id)) _kills++;
    }

    private static void SpawnPack(PlayerInfo player, Vector3 playerPos, int count)
    {
        ID id = PickWeighted(_waveRules.Mobs);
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
            TrySpawnRoamer(player.Machine.transform.position);
    }

    private static void TrySpawnRoamer(Vector3 playerPos)
    {
        if (FriendlyBudgetSpent(playerPos)) return;

        BiomeType biome = GenHelpBiome.GetBiomeType(
            Mathf.RoundToInt(playerPos.x), Mathf.RoundToInt(playerPos.z));

        Pool pool = BiomeRoamers.TryGetValue(biome, out Pool byBiome) ? byBiome : Roamers;
        Vector3Int position = SpawnPlacement.OffScreen(playerPos);

        ID id = PickWeighted(pool);
        for (int i = GroupSize(id); i > 0; i--)
            Entity.Spawn(id, position);
    }

    private static int CountRaidEnemiesNear(Vector3 near, float radius)
    {
        float radiusSqr = radius * radius;
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int count = 0;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true } && (active[i].transform.position - near).sqrMagnitude <= radiusSqr)
                count++;
        return count;
    }

    private static bool FriendlyBudgetSpent(Vector3 playerPos)
    {
        float radiusSqr = (float)Scene.LogicDistance * Scene.LogicDistance;
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        int near = 0, total = 0;
        for (int i = 0; i < active.Count; i++)
        {
            if (active[i].Info is not MobInfo mob || !IsHarmless(mob.id)) continue;
            total++;
            if ((active[i].transform.position - playerPos).sqrMagnitude <= radiusSqr) near++;
        }

        int cap = Mathf.Max(1, Save.Inst.players.Count) * FriendlyCapPerPlayer;
        return near >= FriendlyCapPerPlayer || total >= cap;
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
               $"<color={Red}>{Bar()}</color> <color={Dim}>{_waveRules.Quota - _kills} left</color>";
    }

    private static string Bar()
    {
        int filled = Mathf.RoundToInt(BarCells * (float)_kills / _waveRules.Quota);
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
