using System.Collections.Generic;
using UnityEngine;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public static class Wildlife
{
    private const float Interval = 2.5f;
    private const float PassiveRarity = 0.1f;
    private const int Attempts = 3;
    private const int Cap = 36;
    private const int CapPerPlayer = 5;
    private const int DayCapDivisor = 2;
    private const int GroupScatter = 3;

    private static readonly Pool DefaultPool =
        WeightedPool.Of((ID.Sheep, 1f), (ID.Crow, 0.25f), (ID.Pigeon, 0.2f),
            (ID.MaggotEgg, 0.1f), (ID.Risen, 0.08f), (ID.Undead, 0.1f), (ID.Mole, 0.06f), (ID.Rat, 0.12f), (ID.Gnome, 0.05f),
            (ID.Latcher, 0.06f), (ID.Tick, 0.08f), (ID.Screamer, 0.03f),
            (ID.Thief, 0.04f), (ID.AllyLatcher, 0.04f), (ID.ScavengerScout, 0.02f));

    private static readonly Dictionary<BiomeType, Pool> BiomePools = new()
    {
        [BiomeType.Grass] = WeightedPool.Of((ID.Sheep, 1f), (ID.Crow, 0.25f),
            (ID.MaggotEgg, 0.1f), (ID.Risen, 0.08f), (ID.Undead, 0.1f), (ID.Mole, 0.06f), (ID.Rat, 0.12f), (ID.Gnome, 0.05f),
            (ID.FlowerMimic, 0.08f), (ID.TreeMimic, 0.03f), (ID.Latcher, 0.06f), (ID.Tick, 0.08f),
            (ID.Screamer, 0.03f), (ID.Thief, 0.04f), (ID.AllyLatcher, 0.04f), (ID.ScavengerScout, 0.02f)),
        [BiomeType.Forest] = WeightedPool.Of((ID.Crow, 0.5f), (ID.MaggotEgg, 0.1f),
            (ID.Risen, 0.08f), (ID.Undead, 0.1f), (ID.Mole, 0.06f), (ID.Rat, 0.12f), (ID.Gnome, 0.05f),
            (ID.FlowerMimic, 0.05f), (ID.TreeMimic, 0.05f), (ID.Latcher, 0.05f), (ID.Tick, 0.08f),
            (ID.Screamer, 0.03f), (ID.Thief, 0.04f), (ID.AllyLatcher, 0.04f), (ID.ScavengerScout, 0.02f)),
    };

    private static float _nextPulse;

    public static void Update()
    {
        if (!Helper.IsHost() || Main.CreativeMode || Save.Inst == null || World.IsHub) return;
        if (Time.time < _nextPulse) return;
        _nextPulse = Time.time + Interval;

        int cap = DayCap(Mathf.Min(Cap, Mathf.Max(1, Save.Inst.players.Count) * CapPerPlayer));
        int perPlayer = DayCap(CapPerPlayer);
        float nearSqr = Scene.LogicDistance * Scene.LogicDistance;

        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (!EntityDynamicLoad.IsReady(player)) continue;

            Vector3 origin = player.Machine.transform.position;
            int total = 0;
            int near = 0;
            foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
            {
                if (entity.Info is not MobInfo mob || !IsWildlife(mob.id)) continue;
                total++;
                if ((entity.transform.position - origin).sqrMagnitude <= nearSqr) near++;
            }

            for (int i = 0; i < Attempts && total < cap && near < perPlayer; i++)
            {
                int spawned = Spawn(origin);
                total += spawned;
                near += spawned;
            }
        }
    }

    private static int DayCap(int cap) =>
        Environment.IsNight(Save.Inst.weather) || Weather.DaySwarm ? cap : Mathf.Max(1, cap / DayCapDivisor);

    private static int Spawn(Vector3 origin)
    {
        if (Random.value < PassiveRarity) return 0;

        BiomeType biome = GenHelpBiome.GetBiomeType(Mathf.RoundToInt(origin.x), Mathf.RoundToInt(origin.z));
        Pool pool = BiomePools.TryGetValue(biome, out Pool byBiome) ? byBiome : DefaultPool;
        ID id = WeightedPool.Pick(pool);
        if (!CanSpawn(id)) return 0;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3Int position = SpawnPlacement.OffScreen(origin, angle);

        int group = GroupSize(id);
        for (int i = 0; i < group; i++)
        {
            Vector3Int spot = position;
            if (i > 0)
            {
                float along = Random.Range(-GroupScatter, GroupScatter + 1);
                Vector3 sideways = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * along;
                spot += Vector3Int.RoundToInt(sideways);
                NavMap.TryFindSurface(ref spot);
            }
            Entity.Spawn(id, spot);
        }
        return group;
    }

    private static bool CanSpawn(ID id)
    {
        if (!IsWorldEnemy(id)) return true;
        if (!DestinationEnemyPool.Allows(Save.Inst.Destination, id)) return false;
        if (Save.Inst.Difficulty == MobDifficulty.Peaceful || Siege.Active) return false;
        return id is ID.MaggotEgg or ID.Mole or ID.Undead or ID.TreeMimic or ID.FlowerMimic ||
            Environment.IsNight(Save.Inst.weather) || Weather.DaySwarm;
    }

    private static int GroupSize(ID id) => id switch
    {
        ID.Sheep => Random.Range(2, 5),
        ID.Crow => Random.Range(3, 6),
        ID.Rat => Random.Range(2, 4),
        ID.FlowerMimic => Random.Range(2, 5),
        _ => SiegeArchetypes.GroupSize(id),
    };

    private static bool IsWildlife(ID id) =>
        id is ID.Sheep or ID.Crow or ID.Pigeon or ID.MaggotEgg or ID.Risen or ID.Undead or ID.Mole or ID.Gnome or ID.Rat or ID.TreeMimic or ID.FlowerMimic or ID.Latcher or ID.Tick
            or ID.Screamer or ID.Thief or ID.AllyLatcher or ID.ScavengerScout;

    private static bool IsWorldEnemy(ID id) =>
        id is ID.MaggotEgg or ID.Risen or ID.Undead or ID.Mole or ID.Gnome or ID.Rat or ID.TreeMimic or ID.FlowerMimic or ID.Latcher or ID.Tick
            or ID.Screamer or ID.Thief or ID.AllyLatcher or ID.ScavengerScout;
}
