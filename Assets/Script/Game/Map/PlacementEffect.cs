using System.Collections.Generic;
using UnityEngine;

public static class PlacementEffect
{
    private const float SwingDuration = 0.4f;
    private const float SwingTurns = 1.5f;
    private const float SwingAngle = 75f;
    private const float LiftHeight = 0.25f;
    private const float StartScale = 0.5f;
    private const float PopDuration = 0.28f;

    private static readonly List<SwingingBlock> Active = new List<SwingingBlock>();
    private static Transform _root;

    public static void Block(Vector3Int cell, ID blockId)
    {
        if (_root == null) _root = new GameObject("PlacementEffects").transform;

        GameObject obj = Object.Instantiate(Resources.Load<GameObject>("Prefab/BlockPrefab"), _root);
        obj.name = "PlacedBlockSwing";
        BlockPreview.ApplySolid(obj, blockId);
        Vector3 position = new(cell.x + 0.5f, cell.y, cell.z + 0.5f);
        obj.transform.position = position;

        Active.Add(new SwingingBlock { Object = obj, Position = position, Age = 0f });
    }

    public static void Update()
    {
        float delta = Time.deltaTime;
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            SwingingBlock block = Active[i];
            block.Age += delta;
            if (block.Age >= SwingDuration)
            {
                Object.Destroy(block.Object);
                Active.RemoveAt(i);
                continue;
            }

            Apply(block);
        }
    }

    private static void Apply(SwingingBlock block)
    {
        float t = block.Age / SwingDuration;
        float decay = (1f - t) * (1f - t);
        float angle = SwingAngle * decay * Mathf.Cos(t * Mathf.PI * 2f * SwingTurns);

        float popT = Mathf.Clamp01(block.Age / PopDuration);
        float pop = Mathf.Lerp(StartScale, 1f, EaseOutBack(popT));

        Transform transform = block.Object.transform;
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
        transform.localScale = Vector3.one * pop;
        transform.position = block.Position + Vector3.up * (LiftHeight * decay);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    private sealed class SwingingBlock
    {
        public GameObject Object;
        public Vector3 Position;
        public float Age;
    }
}
