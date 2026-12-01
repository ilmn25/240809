using System.Collections.Generic;
using UnityEngine;

public static class SpriteDebris
{
    private const int Pieces = 7;
    private const int MaxFragments = 240;
    private const float Gravity = 22f;
    private const float BurstUp = 4f;
    private const float BurstSide = 3f;
    private const float Bounce = 0.3f;
    private const float Lifetime = 1.1f;
    private const float FadeTime = 0.4f;
    private const float Spin = 360f;

    private static readonly List<Fragment> Fragments = new();

    public static void Spawn(SpriteRenderer renderer)
    {
        Sprite sprite = renderer?.sprite;
        if (sprite == null) return;

        Transform source = renderer.transform;
        float ground = source.position.y - sprite.bounds.extents.y * source.lossyScale.y;
        for (int x = 0; x < Pieces; x++)
        for (int y = 0; y < Pieces; y++)
            SpawnPiece(renderer, sprite, source, ground, x, y);
    }

    private static void SpawnPiece(SpriteRenderer renderer, Sprite sprite, Transform source, float ground, int x, int y)
    {
        Rect rect = new(
            sprite.textureRect.x + sprite.textureRect.width * x / Pieces,
            sprite.textureRect.y + sprite.textureRect.height * y / Pieces,
            sprite.textureRect.width / Pieces,
            sprite.textureRect.height / Pieces);

        GameObject piece = new("Debris");
        piece.transform.position = source.TransformPoint(PieceOffset(sprite, x, y));
        piece.transform.rotation = source.rotation;
        piece.transform.localScale = source.lossyScale;

        SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
        Sprite pieceSprite = Sprite.Create(sprite.texture, rect, new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit);
        pieceRenderer.sprite = pieceSprite;
        pieceRenderer.sharedMaterial = renderer.sharedMaterial;
        pieceRenderer.sortingLayerID = renderer.sortingLayerID;
        pieceRenderer.sortingOrder = renderer.sortingOrder;

        bool rightSide = x * 2 >= Pieces - 1;
        Vector3 velocity = source.right * (rightSide ? 1f : -1f) * Random.Range(BurstSide * 0.4f, BurstSide)
                           + Vector3.up * Random.Range(BurstUp * 0.5f, BurstUp);

        Fragments.Add(new Fragment
        {
            Object = piece,
            Renderer = pieceRenderer,
            Sprite = pieceSprite,
            Velocity = velocity,
            Spin = Random.Range(-Spin, Spin),
            Ground = ground,
        });

        if (Fragments.Count > MaxFragments)
            TrimOldest();
    }

    private static Vector3 PieceOffset(Sprite sprite, int x, int y)
    {
        Vector3 size = sprite.bounds.size;
        return new Vector3(
            ((x + 0.5f) / Pieces - 0.5f) * size.x,
            ((y + 0.5f) / Pieces - 0.5f) * size.y,
            0f);
    }

    public static void Update()
    {
        float delta = Time.deltaTime;
        for (int i = Fragments.Count - 1; i >= 0; i--)
        {
            Fragment fragment = Fragments[i];
            fragment.Age += delta;
            if (fragment.Age >= Lifetime)
            {
                Discard(fragment);
                Fragments.RemoveAt(i);
                continue;
            }

            Step(fragment, delta);
        }
    }

    private static void Step(Fragment fragment, float delta)
    {
        Transform transform = fragment.Object.transform;
        fragment.Velocity.y -= Gravity * delta;
        Vector3 position = transform.position + fragment.Velocity * delta;

        if (position.y < fragment.Ground)
        {
            position.y = fragment.Ground;
            fragment.Velocity = new Vector3(fragment.Velocity.x * Bounce, -fragment.Velocity.y * Bounce, fragment.Velocity.z * Bounce);
            if (Mathf.Abs(fragment.Velocity.y) < 0.5f) fragment.Velocity.y = 0f;
        }

        transform.position = position;
        transform.rotation = ViewPort.CurrentRotation * Quaternion.Euler(0f, 0f, fragment.Spin * fragment.Age);
        fragment.Renderer.color = new Color(1f, 1f, 1f, Alpha(fragment));
    }

    private static float Alpha(Fragment fragment) =>
        Mathf.Clamp01((Lifetime - fragment.Age) / FadeTime);

    private static void TrimOldest()
    {
        Discard(Fragments[0]);
        Fragments.RemoveAt(0);
    }

    private static void Discard(Fragment fragment)
    {
        Object.Destroy(fragment.Object);
        Object.Destroy(fragment.Sprite);
    }

    private sealed class Fragment
    {
        public GameObject Object;
        public SpriteRenderer Renderer;
        public Sprite Sprite;
        public Vector3 Velocity;
        public float Spin;
        public float Ground;
        public float Age;
    }
}
