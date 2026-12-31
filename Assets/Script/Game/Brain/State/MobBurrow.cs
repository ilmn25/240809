using System.Collections;
using UnityEngine;

class MobBurrow : MobState
{
    private const float SinkTime = 0.3f;
    private const float TravelTime = 0.5f;
    private const float PopTime = 0.35f;
    private const float BurrowDepth = 0.9f;
    private const float RelocateMin = 6f;
    private const float RelocateMax = 12f;
    private const float RelocateSeparation = 3f;
    private const float DustInterval = 0.12f;

    private readonly float _emergeTelegraph;
    private readonly float _relocateMin;
    private readonly float _relocateMax;
    private readonly float _relocateSeparation;
    private CoroutineTask _task;
    private Collider _collider;

    public MobBurrow(float emergeTelegraph = 0f, float relocateMin = RelocateMin, float relocateMax = RelocateMax, float relocateSeparation = RelocateSeparation)
    {
        _emergeTelegraph = emergeTelegraph;
        _relocateMin = relocateMin;
        _relocateMax = relocateMax;
        _relocateSeparation = relocateSeparation;
    }

    public override void OnEnterState()
    {
        Info.Burrowing = true;
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Info.PathingStatus = PathingStatus.Reached;
        _collider = Machine.GetComponent<Collider>();
        if (_collider != null) _collider.enabled = false;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = false;
        Particle.Create(Machine.transform.position, Particles.HitDust, true);
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(Routine());
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.Burrowing = false;
        Info.PathingStatus = PathingStatus.Pending;
        if (_collider != null) _collider.enabled = true;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = true;
    }

    private IEnumerator Routine()
    {
        Vector3 origin = Machine.transform.position;
        Vector3 destination = PickDestination(origin);
        Vector3 buried = new Vector3(origin.x, origin.y - BurrowDepth, origin.z);
        Vector3 buriedDestination = new Vector3(destination.x, destination.y - BurrowDepth, destination.z);

        yield return MoveTo(buried, SinkTime, false);
        yield return MoveTo(buriedDestination, TravelTime, true);
        yield return Telegraph(destination);
        yield return MoveTo(destination, PopTime, false);

        Particle.Create(destination, Particles.HitDust, true);
        Machine.SetState<DefaultState>();
    }

    private IEnumerator Telegraph(Vector3 point)
    {
        float remaining = _emergeTelegraph;
        float dustTimer = 0f;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            dustTimer -= Time.deltaTime;
            if (dustTimer <= 0f)
            {
                dustTimer = DustInterval;
                Particle.Create(point + Vector3.up * 0.1f, Particles.HitDust, false);
            }
            yield return null;
        }
    }

    private IEnumerator MoveTo(Vector3 target, float duration, bool dust)
    {
        Vector3 origin = Machine.transform.position;
        float elapsed = 0f;
        float dustTimer = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Vector3 position = Vector3.Lerp(origin, target, Mathf.Clamp01(elapsed / duration));
            Move(position);
            if (dust) DustStep(ref dustTimer, position);
            yield return null;
        }
        Move(target);
    }

    private void Move(Vector3 position)
    {
        Machine.transform.position = position;
        Info.position = position;
    }

    private void DustStep(ref float timer, Vector3 position)
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = DustInterval;
        Vector3Int cell = Vector3Int.FloorToInt(position);
        float surfaceY = NavMap.TryFindSurface(ref cell) ? cell.y : position.y + BurrowDepth;
        Particle.Create(new Vector3(position.x, surfaceY + 0.1f, position.z), Particles.HitDust, false);
    }

    private Vector3 PickDestination(Vector3 origin)
    {
        Vector3 anchor = Info.Target != null && !Info.Target.Destroyed ? Info.Target.position : origin;
        return BurrowSpot.Pick(origin, anchor, _relocateMin, _relocateMax, _relocateSeparation);
    }
}
