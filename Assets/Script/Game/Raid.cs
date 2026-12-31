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
    private const float DaySpawnMinInterval = 135f;
    private const float DaySpawnMaxInterval = 360f;
    internal const float BreakDuration = 12f;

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

    private static readonly ID[] Relics =
    {
        ID.PetrifiedDelver, ID.ThousandMenWedge, ID.StarCompass, ID.UnheardBell, ID.SunSphere, ID.BlazeReap,
    };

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
    private static float _nextDaySpawn;
    private static float _breakRemaining;

    public static int Wave => Save.Inst != null ? Save.Inst.wave : 0;
    internal static bool Active => _active;
    internal static string Name => _name;
    internal static int Kills => _kills;
    internal static int Quota => _waveRules.Quota + _bonusQuota;
    internal static float BreakRemaining => _breakRemaining;
    internal static bool Visible =>
        Save.Inst != null && Save.Inst.Difficulty != MobDifficulty.Peaceful && !World.IsHub &&
        (_active || _breakRemaining > 0f || Environment.NightCountdown > 0f);

    private static bool RaidsDisabled =>
        Main.CreativeMode || Save.Inst.Difficulty == MobDifficulty.Peaceful || World.IsHub;

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null || (_run != null && _run.Running)) return;
        _active = false;
        _kills = 0;
        _spawned = 0;
        _bonusQuota = 0;
        _breakRemaining = 0f;
        _name = null;
        _nextDaySpawn = Time.time + Random.Range(DaySpawnMinInterval, DaySpawnMaxInterval);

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
                _breakRemaining = 0f;
                EntityDynamicLoad.DespawnRaiders();
                yield return null;
                continue;
            }

            if (!Environment.IsNight(Save.Inst.weather))
            {
                _breakRemaining = 0f;
                TrySpawnDayRaider();
                yield return null;
                continue;
            }

            BeginRaid();
            yield return WaveLoop(world);
            if (Save.Inst != world || !Helper.IsHost() || RaidsDisabled) continue;

            EndRaid();
            _breakRemaining = BreakDuration;
            while (_breakRemaining > 0f)
            {
                if (Save.Inst != world || !Helper.IsHost() || RaidsDisabled) break;
                if (!Environment.IsNight(Save.Inst.weather)) break;
                _breakRemaining -= Time.deltaTime;
                yield return null;
            }
            _breakRemaining = 0f;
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
        _nextDaySpawn = Time.time + Random.Range(DaySpawnMinInterval, DaySpawnMaxInterval);
        BarkModule.Notify($"Wave {Wave} down. A short break — surface now or hold for the next.", BarkModule.RaidWarnColor);
    }

    private static void TrySpawnDayRaider()
    {
        if (Time.time < _nextDaySpawn) return;
        if (EntityDynamicLoad.RandomReadyPlayer() is not PlayerInfo player) return;
        if (HasRelentlessEnemy())
        {
            _nextDaySpawn = Time.time + Random.Range(DaySpawnMinInterval, DaySpawnMaxInterval);
            return;
        }

        _nextDaySpawn = Time.time + Random.Range(DaySpawnMinInterval, DaySpawnMaxInterval);
        Pool pool = MoonEnemyPool.For(Save.Inst.Moon);
        int pack = Mathf.Min(4, 1 + Save.Inst.day / 3);
        for (int i = 0; i < pack; i++)
        {
            ID id = WeightedPool.Pick(pool);
            RaidArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private static bool HasRelentlessEnemy()
    {
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
            if (entity.Info is EnemyInfo { Relentless: true }) return true;
        return false;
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
        if (_kills >= Quota) DropRelic(enemy);
    }

    private static void DropRelic(EnemyInfo enemy)
    {
        if (!Helper.IsHost()) return;
        Vector3 position = enemy.Machine != null ? enemy.Machine.transform.position : enemy.position;
        Entity.SpawnItem(Relics[Random.Range(0, Relics.Length)], position);
        BarkModule.Notify("The last of the raid falls — a relic is left behind.", BarkModule.RaidWarnColor);
    }

    private static void SpawnPack(PlayerInfo player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ID id = WeightedPool.Pick(_waveRules.Mobs);
            _spawned += RaidArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.Difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        float party = 1f + PartyQuotaPerPlayer * Mathf.Max(0, Save.Inst.PlayerCount - 1);
        int quota = Mathf.RoundToInt(BaseQuota * (1f + 0.45f * Mathf.Sqrt(wave - 1)) * scale * party);
        if (IsBossWave(wave)) return new WaveRules(1, BaseSpawnInterval, 1, MoonEnemyPool.BossesFor(Save.Inst.Moon));

        float interval = BaseSpawnInterval * Mathf.Sqrt(BaseQuota / (float)quota);
        return new WaveRules(quota, interval, quota / 2, MoonEnemyPool.For(Save.Inst.Moon));
    }

    private static int TierOf(int wave)
    {
        if (wave <= 4) return 0;
        if (wave <= 10) return 1;
        if (wave <= 18) return 2;
        if (wave <= 28) return 3;
        return 4;
    }

}
