using UnityEngine;

public static class WireframeBox
{
    public const int EdgeCount = 12;

    private static readonly (int start, int end)[] Edges =
    {
        (0, 1), (1, 2), (2, 3), (3, 0),
        (4, 5), (5, 6), (6, 7), (7, 4),
        (0, 4), (1, 5), (2, 6), (3, 7)
    };
    private static readonly Vector3[] Corners = new Vector3[8];

    public static Material CreateMaterial() => new(Shader.Find("Sprites/Default"));

    public static void CreateLines(LineRenderer[] lines, Transform parent, string namePrefix,
        Material material, Color color, float width, bool useWorldSpace)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            GameObject edgeObject = new($"{namePrefix}{i}");
            if (parent != null) edgeObject.transform.SetParent(parent, false);

            LineRenderer line = edgeObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.startColor = color;
            line.endColor = color;
            line.startWidth = width;
            line.endWidth = width;
            line.positionCount = 2;
            line.useWorldSpace = useWorldSpace;
            lines[i] = line;
        }
    }

    public static void SetColor(LineRenderer[] lines, Color color)
    {
        for (int i = 0; i < EdgeCount; i++)
        {
            lines[i].startColor = color;
            lines[i].endColor = color;
        }
    }

    public static void SetBounds(LineRenderer[] lines, Vector3 min, Vector3 max)
    {
        Corners[0] = new Vector3(min.x, min.y, min.z);
        Corners[1] = new Vector3(max.x, min.y, min.z);
        Corners[2] = new Vector3(max.x, min.y, max.z);
        Corners[3] = new Vector3(min.x, min.y, max.z);
        Corners[4] = new Vector3(min.x, max.y, min.z);
        Corners[5] = new Vector3(max.x, max.y, min.z);
        Corners[6] = new Vector3(max.x, max.y, max.z);
        Corners[7] = new Vector3(min.x, max.y, max.z);

        for (int i = 0; i < EdgeCount; i++)
        {
            (int start, int end) = Edges[i];
            lines[i].SetPosition(0, Corners[start]);
            lines[i].SetPosition(1, Corners[end]);
        }
    }

    public static void Hide(LineRenderer[] lines)
    {
        foreach (LineRenderer line in lines)
        {
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.zero);
        }
    }
}
