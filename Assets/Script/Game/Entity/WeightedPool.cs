using System.Linq;

using Random = UnityEngine.Random;
using Pool = System.Collections.Generic.List<(ID id, float weight)>;

public static class WeightedPool
{
    public static Pool Of(params (ID id, float weight)[] entries) => entries.ToList();

    public static ID Pick(Pool pool)
    {
        float total = 0f;
        foreach (var (_, weight) in pool) total += weight;

        float roll = Random.value * total;
        foreach (var (id, weight) in pool)
            if ((roll -= weight) <= 0f) return id;
        return pool[^1].id;
    }
}
