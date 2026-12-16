using System.Collections.Generic;
using UnityEngine;

public class BlockPreview 
{ 
    private static readonly Dictionary<ID, (Mesh mesh, Material valid, Material invalid, Material solid)> Cache = new();

    private const float Opacity = 0.45f;
    private static readonly Color InvalidTint = new(1f, 0.15f, 0.15f);
    
    private static List<Vector3> _vertices;
    private static List<int> _triangles;
    private static List<Vector2> _uvs;
    private static List<Vector3> _normals;  
     
    /// <summary>Apply a block's generated mesh/material display and scale. Shared by the
    /// placement preview, the cursor aim overlay and placed blocks so all render identically.
    /// When <paramref name="valid"/> is false the preview is tinted red.</summary>
    public static void Apply(GameObject obj, ID blockID, float scale, bool valid = true)
    {
        var cached = GetCached(blockID);
        ApplyTo(obj, cached.mesh, valid ? cached.valid : cached.invalid, scale);
    }

    public static void ApplySolid(GameObject obj, ID blockID, float scale = 1f)
    {
        var cached = GetCached(blockID);
        ApplyTo(obj, cached.mesh, cached.solid, scale);
    }

    private static void ApplyTo(GameObject obj, Mesh mesh, Material material, float scale)
    {
        GameObject sprite = obj.transform.Find("sprite").gameObject;
        sprite.GetComponent<MeshFilter>().mesh = mesh;
        sprite.GetComponent<MeshRenderer>().sharedMaterial = material;
        obj.transform.localScale = Vector3.one * scale;
    }

    private static (Mesh mesh, Material valid, Material invalid, Material solid) GetCached(ID blockID)
    {
        if (Cache.TryGetValue(blockID, out var cached)) return cached;

        GenerateMesh();
        Mesh mesh = new()
        {
            vertices = _vertices.ToArray(),
            triangles = _triangles.ToArray(),
            uv = _uvs.ToArray(),
            normals = _normals.ToArray()
        };

        cached = (mesh, CreateMaterial(blockID, null), CreateMaterial(blockID, InvalidTint), CreateSolidMaterial(blockID));
        Cache[blockID] = cached;
        return cached;
    }

    private static Material CreateSolidMaterial(ID blockID) =>
        new(Resources.Load<Material>(Block.MeshMaterialPath))
        {
            mainTexture = Resources.Load<Texture2D>($"Texture/Tileset/{blockID}")
        };

    private static Material CreateMaterial(ID blockID, Color? tint)
    {
        Material meshMaterial = CreateSolidMaterial(blockID);

        meshMaterial.SetFloat("_Mode", 3);
        meshMaterial.SetFloat("_Surface", 1);
        meshMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        meshMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        meshMaterial.SetInt("_ZWrite", 0);
        meshMaterial.DisableKeyword("_ALPHATEST_ON");
        meshMaterial.EnableKeyword("_ALPHABLEND_ON");
        meshMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        meshMaterial.renderQueue = 3000;

        Color color = tint ?? meshMaterial.color;
        color.a = Opacity;
        meshMaterial.color = color;

        return meshMaterial;
    }
   
    private static void GenerateMesh()
    {
        _vertices = new List<Vector3>();
        _triangles = new List<int>();
        _uvs = new List<Vector2>();
        _normals = new List<Vector3>(); 
 
        AddFace(1, 36);//top
        AddFace(4, 84);//front
        AddFace(3, 84);//back
        AddFace(5, 84);//left
        AddFace(6, 84);//right
        AddFace(2, 33); // bottem 
    }

    private static void AddFace(int direction, int textureIndex)
    { 
        int vertexIndex = _vertices.Count;
        Vector3[] faceVertices = new Vector3[4];
        Vector3 normal = Vector3.zero;

        if (direction == 1) //top
        {
            faceVertices[0] = new Vector3(0, 1, 0);
            faceVertices[1] = new Vector3(1, 1, 0);
            faceVertices[2] = new Vector3(1, 1, 1);
            faceVertices[3] = new Vector3(0, 1, 1);
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 2, vertexIndex + 1, vertexIndex, vertexIndex + 3, vertexIndex + 2 });
            normal = new Vector3(0, 1, 0);
        }
        else if (direction == 2) //down
        {
            faceVertices[0] = new Vector3(0, 0, 1);
            faceVertices[1] = new Vector3(1, 0, 1);
            faceVertices[2] = new Vector3(1, 0, 0);
            faceVertices[3] = new Vector3(0, 0, 0); 
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 2, vertexIndex + 1, vertexIndex, vertexIndex + 3, vertexIndex + 2 });
            normal = new Vector3(0, -1, 0);
        }
        else if (direction == 3) //back
        {
            faceVertices[0] = new Vector3(0, 0, 1);
            faceVertices[1] = new Vector3(1, 0, 1);
            faceVertices[2] = new Vector3(1, 1, 1);
            faceVertices[3] = new Vector3(0, 1, 1);
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 1, vertexIndex + 2, vertexIndex, vertexIndex + 2, vertexIndex + 3 });
            normal = new Vector3(0, 0, 1);
        }
        else if (direction == 4) //front
        {
            faceVertices[0] = new Vector3(0, 0, 0);
            faceVertices[1] = new Vector3(1, 0, 0);
            faceVertices[2] = new Vector3(1, 1, 0);
            faceVertices[3] = new Vector3(0, 1, 0);
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 2, vertexIndex + 1, vertexIndex, vertexIndex + 3, vertexIndex + 2 });
            normal = new Vector3(0, 0, -1);
        }
        else if (direction == 5) //left
        {
            faceVertices[0] = new Vector3(0, 0, 0);
            faceVertices[1] = new Vector3(0, 0, 1);
            faceVertices[2] = new Vector3(0, 1, 1);
            faceVertices[3] = new Vector3(0, 1, 0);
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 1, vertexIndex + 2, vertexIndex, vertexIndex + 2, vertexIndex + 3 });
            normal = new Vector3(-1, 0, 0);
        }
        else if (direction == 6) //right
        {
            faceVertices[0] = new Vector3(1, 0, 0);
            faceVertices[1] = new Vector3(1, 0, 1);
            faceVertices[2] = new Vector3(1, 1, 1);
            faceVertices[3] = new Vector3(1, 1, 0);
            _triangles.AddRange(new int[] { vertexIndex, vertexIndex + 2, vertexIndex + 1, vertexIndex, vertexIndex + 3, vertexIndex + 2 });
            normal = new Vector3(1, 0, 0);  
        }
        
        _vertices.AddRange(faceVertices); 
        for (int i = 0; i < 4; i++)
            _normals.Add(normal);

        Vector2Int tile = Block.GetTileRect(textureIndex); 
        Vector2[] spriteUVs = new Vector2[] {
            new(tile.x / (float)Block.TextureWidth, tile.y / (float)Block.TextureHeight),
            new((tile.x + Block.TileSize) / (float)Block.TextureWidth, tile.y / (float)Block.TextureHeight),
            new((tile.x + Block.TileSize) / (float)Block.TextureWidth, (tile.y + Block.TileSize) / (float)Block.TextureHeight),
            new(tile.x / (float)Block.TextureWidth, (tile.y + Block.TileSize) / (float)Block.TextureHeight)
        };
        _uvs.AddRange(spriteUVs);
    }
}

