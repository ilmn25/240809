using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public enum MobDifficulty { Moderate = 0, Peaceful = 1, Overwhelming = 2 }

public static class Siege
{
    static Siege() => EnemyInfo.Killed += OnEnemyKilled;

    private const float BaseSpawnInterval = 2.8f;
    private const int BaseQuota = 6;
    private const int BossInterval = 5;
    private const float PartyQuotaPerPlayer = 0.4f;
    private const float DaySpawnMinInterval = 135f;
    private const float DaySpawnMaxInterval = 360f;
    private const int MaxDayPack = 4;
    private const int UmbraHorde = 30;
    private const float MiasmaSpawnIntervalScale = 0.5f;
    internal const float BreakDuration = 37.8f;

    private readonly struct WaveRules
    {
        public readonly int Quota;
        public readonly Pool Mobs;

        public WaveRules(int quota, Pool mobs)
        {
            Quota = quota;
            Mobs = mobs;
        }
    }

    private static readonly ID[] Relics =
    {
        ID.PetrifiedDelver, ID.ThousandMenWedge, ID.StarCompass, ID.UnheardBell, ID.SunSphere, ID.BlazeReap,
    };

    private static readonly string[][] SiegeNames =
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
    private static bool _umbraHordeArmed = true;
    private static int _spawned;
    private static EnemyInfo _relicBearer;
    private static float _nextDaySpawn;
    private static float _breakRemaining;

    public static int Wave => Save.Inst != null ? Save.Inst.wave : 0;
    internal static bool Active => _active;
    internal static string Name => _name;
    internal static int Spawned => _spawned;
    internal static int Quota => _waveRules.Quota;
    internal static float BreakRemaining => _breakRemaining;
    internal static bool Visible =>
        Save.Inst != null && Save.Inst.Difficulty != MobDifficulty.Peaceful && !World.IsHub &&
        (_active || _breakRemaining > 0f || Environment.NightCountdown > 0f);

    private static bool SiegesDisabled =>
        Main.CreativeMode || Save.Inst.Difficulty == MobDifficulty.Peaceful || World.IsHub;

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;

        UpdateUmbraHorde();
        if (_run != null && _run.Running) return;
        _active = false;
        _spawned = 0;
        _relicBearer = null;
        _breakRemaining = 0f;
        _name = null;
        _nextDaySpawn = Time.time + NextDaySpawnDelay();

        if (!SiegesDisabled)
        {
            BarkModule.Notify("They'll be back tonight. I'd best be ready.", BarkModule.SiegeWarnColor);
            Audio.PlaySFX(SfxID.Notification);
        }

        _run = new CoroutineTask(Run(Save.Inst));
    }

    private static IEnumerator Run(Save world)
    {
        while (Save.Inst == world && Helper.IsHost())
        {
            if (SiegesDisabled || !Main.InGameplay)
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

            BeginSiege();
            yield return WaveLoop(world);
            if (Save.Inst != world || !Helper.IsHost() || SiegesDisabled) continue;

            EndSiege();
            _breakRemaining = BreakDuration;
            while (_breakRemaining > 0f)
            {
                if (Save.Inst != world || !Helper.IsHost() || SiegesDisabled) break;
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
        float nextSpawn = BaseSpawnInterval * 2f;
        while (_spawned < Quota)
        {
            if (!Helper.IsHost() || Save.Inst != world || SiegesDisabled) yield break;

            elapsed += Time.deltaTime;
            if (elapsed >= nextSpawn)
            {
                int before = _spawned;
                if (TrySpawnPack())
                    nextSpawn = elapsed + BaseSpawnInterval * Mathf.Max(1, _spawned - before);
            }
            yield return null;
        }

        _relicBearer = PickRelicBearer();
    }

    private static void UpdateUmbraHorde()
    {
        if (SiegesDisabled || !Main.InGameplay || !Weather.Umbra)
        {
            _umbraHordeArmed = true;
            return;
        }

        if (!_umbraHordeArmed) return;
        if (EntityDynamicLoad.RandomReadyPlayer() is not PlayerInfo player) return;

        _umbraHordeArmed = false;
        SpawnUmbraHorde(player);
    }

    private static void SpawnUmbraHorde(PlayerInfo player)
    {
        Pool pool = DestinationEnemyPool.For(Save.Inst.Destination);
        for (int i = 0; i < UmbraHorde; i++)
            SiegeArchetypes.Spawn(WeightedPool.Pick(pool), player, Random.Range(0f, Mathf.PI * 2f));
        BarkModule.Notify("The umbra was waiting. They're everywhere!", BarkModule.SiegeWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void BeginSiege()
    {
        _active = true;
        Save.Inst.wave++;
        _spawned = 0;
        _waveRules = RulesForWave(Wave);

        int tier = TierOf(Wave);
        if (Wave == 1 || tier != TierOf(Wave - 1))
        {
            _name = SiegeNames[tier][Random.Range(0, SiegeNames[tier].Length)];
            BarkModule.Notify($"It's the {_name}!", BarkModule.SiegeWarnColor);
        }

        BarkModule.Notify($"They're coming!", BarkModule.SiegeWarnColor);
        if (IsBossWave(Wave))
            BarkModule.Notify("Something big is leading them...", BarkModule.SiegeWarnColor);
        Audio.PlaySFX(SfxID.Notification);
    }

    private static void EndSiege()
    {
        _active = false;
        _nextDaySpawn = Time.time + NextDaySpawnDelay();
        BarkModule.Notify($"Wave {Wave} down. A short break — extract now or hold for the next.", BarkModule.SiegeWarnColor);
    }

    private static float NextDaySpawnDelay() => Random.Range(DaySpawnMinInterval, DaySpawnMaxInterval) *
        (Weather.DaySwarm ? MiasmaSpawnIntervalScale : 1f);

    private static void TrySpawnDayRaider()
    {
        if (Time.time < _nextDaySpawn) return;
        if (EntityDynamicLoad.RandomReadyPlayer() is not PlayerInfo player) return;
        if (HasRelentlessEnemy())
        {
            _nextDaySpawn = Time.time + NextDaySpawnDelay();
            return;
        }

        _nextDaySpawn = Time.time + NextDaySpawnDelay();
        Pool pool = DestinationEnemyPool.For(Save.Inst.Destination);
        int pack = Mathf.Min(MaxDayPack, (Weather.DaySwarm ? 2 : 1) + Save.Inst.day / 3);
        for (int i = 0; i < pack; i++)
        {
            ID id = WeightedPool.Pick(pool);
            SiegeArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private static bool HasRelentlessEnemy()
    {
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
            if (entity.Info is EnemyInfo { Relentless: true }) return true;
        return false;
    }

    private static bool TrySpawnPack()
    {
        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return false;

        int pack = Mathf.Min(4, 1 + Wave / 4);
        SpawnPack(player, Mathf.Min(pack, Quota - _spawned));
        return true;
    }

    private static EnemyInfo PickRelicBearer()
    {
        List<EntityMachine> active = EntityDynamicLoad.ActiveEntities;
        EnemyInfo pick = null;
        int seen = 0;
        for (int i = 0; i < active.Count; i++)
            if (active[i].Info is EnemyInfo { Relentless: true } enemy && Random.Range(0, ++seen) == 0)
                pick = enemy;
        return pick;
    }

    private static bool IsBossWave(int wave) => wave % BossInterval == 0;

    private static void OnEnemyKilled(EnemyInfo enemy)
    {
        if (enemy != _relicBearer) return;
        _relicBearer = null;
        DropRelic(enemy);
    }

    private static void DropRelic(EnemyInfo enemy)
    {
        if (!Helper.IsHost()) return;
        Vector3 position = enemy.Machine != null ? enemy.Machine.transform.position : enemy.position;
        Entity.SpawnItem(Relics[Random.Range(0, Relics.Length)], position);
        BarkModule.Notify("The last of the siege falls — a relic is left behind.", BarkModule.SiegeWarnColor);
    }

    private static void SpawnPack(PlayerInfo player, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ID id = WeightedPool.Pick(_waveRules.Mobs);
            _spawned += SiegeArchetypes.Spawn(id, player, Random.Range(0f, Mathf.PI * 2f));
        }
    }

    private static WaveRules RulesForWave(int wave)
    {
        float scale = Save.Inst.Difficulty == MobDifficulty.Overwhelming ? 1.5f : 1f;
        float party = 1f + PartyQuotaPerPlayer * Mathf.Max(0, Save.Inst.PlayerCount - 1);
        int quota = Mathf.RoundToInt(BaseQuota * (1f + 0.45f * Mathf.Sqrt(wave - 1)) * scale * party);
        if (IsBossWave(wave)) return new WaveRules(1, DestinationEnemyPool.BossesFor(Save.Inst.Destination));

        return new WaveRules(quota, DestinationEnemyPool.For(Save.Inst.Destination));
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
