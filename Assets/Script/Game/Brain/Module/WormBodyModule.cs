using System.Collections.Generic;
using UnityEngine;

/// <summary>Drapes a chain of hittable body segments behind a worm: every segment sits a fixed
/// distance back along the head's recent path, so the whole body dives and surfaces with it.
/// Killing a segment splits the tail off as its own worm.</summary>
public class WormBodyModule : MobModule
{
    private const float SegmentSpacing = 0.55f;
    private const float SampleStep = 0.1f;
    private const float TeleportDistance = 3f;
    private const int MinParts = 3;

    private readonly int _segmentCount;
    private readonly List<Vector3> _trail = new List<Vector3>();
    private readonly List<GiantWormSegmentMachine> _segments = new List<GiantWormSegmentMachine>();
    private Vector3 _lastHead;
    private Vector3 _backDir = Vector3.left;
    private bool _needsSpawn;

    public WormBodyModule(int segmentCount)
    {
        _segmentCount = segmentCount;
        updateMode = UpdateMode.Everyone;
    }

    public override void Initialize()
    {
        _segments.Clear();
        _trail.Clear();
        _lastHead = Machine.transform.position;
        _trail.Add(_lastHead);
        _needsSpawn = Helper.IsHost();
    }

    public override void Terminate()
    {
        for (int i = 0; i < _segments.Count; i++)
            if (_segments[i] != null && _segments[i].Info != null)
                _segments[i].Info.Destroy();
        _segments.Clear();
    }

    public override void Update()
    {
        if (!Helper.IsHost()) return;

        if (_needsSpawn)
        {
            _needsSpawn = false;
            for (int i = 0; i < _segmentCount; i++)
                SpawnSegment();
        }

        Vector3 head = Machine.transform.position;
        UpdateTrail(head);

        for (int i = _segments.Count - 1; i >= 0; i--)
        {
            GiantWormSegmentMachine segment = _segments[i];
            if (!IsLive(segment))
            {
                _segments.RemoveAt(i);
                continue;
            }
            Place(segment, (i + 1) * SegmentSpacing);
        }

        if (_segments.Count + 1 < MinParts) KillWorm();
    }

    private bool IsLive(GiantWormSegmentMachine segment)
    {
        return segment != null && segment.OwnedBy(this) &&
            segment.Info != null && !segment.Info.Destroyed;
    }

    public void Adopt(List<GiantWormSegmentMachine> segments, List<Vector3> trail)
    {
        _needsSpawn = false;
        _segments.Clear();
        _segments.AddRange(segments);
        for (int i = 0; i < _segments.Count; i++)
            _segments[i].SetOwner(this);

        Vector3 head = Machine.transform.position;
        _trail.Clear();
        _trail.Add(head);
        if (trail != null) _trail.AddRange(trail);
        _lastHead = head;
    }

    public void OnSegmentKilled(GiantWormSegmentMachine dead)
    {
        if (!Helper.IsHost()) return;
        int index = _segments.IndexOf(dead);
        if (index < 0) return;
        _segments.RemoveAt(index);

        List<GiantWormSegmentMachine> tail = new List<GiantWormSegmentMachine>();
        for (int i = _segments.Count - 1; i >= index; i--)
        {
            GiantWormSegmentMachine segment = _segments[i];
            _segments.RemoveAt(i);
            if (segment != null && segment.OwnedBy(this) &&
                segment.Info != null && !segment.Info.Destroyed)
                tail.Insert(0, segment);
        }
        if (tail.Count + 1 >= MinParts) SpawnTailWorm(tail, dead);
        else DestroySegments(tail);

        if (_segments.Count + 1 < MinParts) KillWorm();
    }

    private void SpawnTailWorm(List<GiantWormSegmentMachine> tail, GiantWormSegmentMachine dead)
    {
        List<Vector3> trail = new List<Vector3>(tail.Count);
        for (int i = 0; i < tail.Count; i++)
            trail.Add(tail[i].transform.position);

        Vector3Int cell = Vector3Int.FloorToInt(dead.transform.position);
        NavMap.TryFindSurface(ref cell);
        bool relentless = Info is EnemyInfo { Relentless: true };
        var spawned = Entity.Spawn(ID.GiantWorm, cell);
        if (spawned is EnemyInfo enemy) enemy.Relentless = relentless;
        ((GiantWormMachine)spawned.Machine).AdoptSegments(tail, trail);
    }

    private void KillWorm()
    {
        List<GiantWormSegmentMachine> segments = new List<GiantWormSegmentMachine>(_segments);
        _segments.Clear();
        DestroySegments(segments);
        if (Info is EnemyInfo enemy) enemy.Health = 0;
    }

    private static void DestroySegments(List<GiantWormSegmentMachine> segments)
    {
        for (int i = 0; i < segments.Count; i++)
        {
            GiantWormSegmentMachine segment = segments[i];
            if (segment == null || segment.Info == null) continue;
            segment.SetOwner(null);
            segment.Info.Destroy();
        }
    }

    private void SpawnSegment()
    {
        Vector3Int cell = Vector3Int.FloorToInt(Machine.transform.position);
        var info = Entity.Spawn(ID.GiantWormSegment, cell);
        GiantWormSegmentMachine segment = (GiantWormSegmentMachine)info.Machine;
        segment.SetOwner(this);
        _segments.Add(segment);
    }

    private void Place(GiantWormSegmentMachine segment, float distance)
    {
        Vector3 point = PointBehind(distance);
        segment.transform.position = point;
        segment.Info.position = point;
        segment.SetVisible(!NavMap.IsBlocked(point));
    }

    private void UpdateTrail(Vector3 head)
    {
        if (Vector3.Distance(head, _lastHead) > TeleportDistance) _trail.Clear();
        _lastHead = head;

        if (_trail.Count == 0) _trail.Add(head);
        else _trail[0] = head;
        if (_trail.Count < 2 || Vector3.Distance(head, _trail[1]) >= SampleStep)
            _trail.Insert(1, head);

        float length = 0f;
        float keep = (_segmentCount + 2) * SegmentSpacing;
        for (int i = 0; i + 1 < _trail.Count; i++)
        {
            length += Vector3.Distance(_trail[i], _trail[i + 1]);
            if (length <= keep) continue;
            _trail.RemoveRange(i + 2, _trail.Count - i - 2);
            break;
        }

        if (_trail.Count > 1)
        {
            Vector3 back = _trail[_trail.Count - 1] - _trail[_trail.Count - 2];
            if (back.sqrMagnitude > 0.0001f) _backDir = back.normalized;
        }
    }

    private Vector3 PointBehind(float distance)
    {
        float walked = 0f;
        for (int i = 0; i + 1 < _trail.Count; i++)
        {
            float step = Vector3.Distance(_trail[i], _trail[i + 1]);
            if (step <= 0f) continue;
            if (walked + step >= distance)
                return Vector3.Lerp(_trail[i], _trail[i + 1], (distance - walked) / step);
            walked += step;
        }

        return _trail[_trail.Count - 1] + _backDir * (distance - walked);
    }
}
