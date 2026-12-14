using System.Collections.Generic;
using UnityEngine;

/// <summary>Drapes a chain of body sprites behind a worm: every segment sits a fixed
/// distance back along the head's recent path, so the whole body dives and surfaces with
/// it. Segments buried in rock are hidden.</summary>
public class WormBodyModule : MobModule
{
    private const float SegmentSpacing = 0.55f;
    private const float SampleStep = 0.1f;
    private const float TeleportDistance = 3f;

    private readonly int _segmentCount;
    private readonly List<Vector3> _trail = new List<Vector3>();
    private SpriteRenderer[] _segments;
    private Vector3 _lastHead;
    private Vector3 _backDir = Vector3.left;
    private bool _burrowed;

    public WormBodyModule(int segmentCount)
    {
        _segmentCount = segmentCount;
        updateMode = UpdateMode.Everyone;
    }

    public override void Initialize()
    {
        SpriteRenderer head = Info.SpriteCharRenderer;
        _segments = new SpriteRenderer[_segmentCount];
        for (int i = 0; i < _segmentCount; i++)
        {
            GameObject segment = new GameObject("WormBody");
            SpriteRenderer renderer = segment.AddComponent<SpriteRenderer>();
            renderer.sprite = head.sprite;
            renderer.color = head.color;
            renderer.sharedMaterial = head.sharedMaterial;
            renderer.sortingLayerID = head.sortingLayerID;
            renderer.sortingOrder = head.sortingOrder;
            renderer.shadowCastingMode = head.shadowCastingMode;
            renderer.enabled = false;
            segment.transform.localScale = head.transform.lossyScale;
            _segments[i] = renderer;
        }

        _trail.Clear();
        _lastHead = Machine.transform.position;
        _trail.Add(_lastHead);
    }

    public override void Terminate()
    {
        for (int i = 0; i < _segments.Length; i++)
            Object.Destroy(_segments[i].gameObject);
        _segments = null;
    }

    public override void Update()
    {
        Vector3 head = Machine.transform.position;

        if (Info.Burrowing) _burrowed = true;
        else if (_burrowed)
        {
            _burrowed = false;
            _trail.Clear();
            _trail.Add(head);
            _lastHead = head;
        }

        UpdateTrail(head);

        for (int i = 0; i < _segments.Length; i++)
            Place(_segments[i], (i + 1) * SegmentSpacing);
    }

    private void UpdateTrail(Vector3 head)
    {
        if (Vector3.Distance(head, _lastHead) > TeleportDistance) _trail.Clear();
        _lastHead = head;

        if (_trail.Count == 0) _trail.Add(head);
        else _trail[0] = head;
        if (_trail.Count < 2 || FlatDistance(head, _trail[1]) >= SampleStep)
            _trail.Insert(1, head);

        float length = 0f;
        float keep = (_segmentCount + 2) * SegmentSpacing;
        for (int i = 0; i + 1 < _trail.Count; i++)
        {
            length += FlatDistance(_trail[i], _trail[i + 1]);
            if (length <= keep) continue;
            _trail.RemoveRange(i + 2, _trail.Count - i - 2);
            break;
        }

        if (_trail.Count > 1)
        {
            Vector3 back = _trail[_trail.Count - 1] - _trail[_trail.Count - 2];
            back.y = 0f;
            if (back.sqrMagnitude > 0.0001f) _backDir = back.normalized;
        }
    }

    private void Place(SpriteRenderer segment, float distance)
    {
        Vector3 point = PointBehind(distance);
        segment.transform.position = point;
        segment.transform.rotation = ViewPort.CurrentRotation;
        segment.enabled = !NavMap.IsBlocked(point);
    }

    private Vector3 PointBehind(float distance)
    {
        float walked = 0f;
        for (int i = 0; i + 1 < _trail.Count; i++)
        {
            float step = FlatDistance(_trail[i], _trail[i + 1]);
            if (step <= 0f) continue;
            if (walked + step >= distance)
                return Vector3.Lerp(_trail[i], _trail[i + 1], (distance - walked) / step);
            walked += step;
        }

        return _trail[_trail.Count - 1] + _backDir * (distance - walked);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
