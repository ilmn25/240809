using System;
using UnityEngine;

class MobInterpose : MobState
{
    private const float GoalInterval = 0.75f;
    private const float GoalMoveThreshold = 1.5f;

    private readonly Func<Vector3> _anchor;
    private float _timer;
    private Vector3 _goal;

    public MobInterpose(Func<Vector3> anchor)
    {
        _anchor = anchor;
    }

    public override void OnEnterState() => UpdateGoal(true);

    public override void OnUpdateState()
    {
        if (Info.Target == null || Info.Target.Destroyed ||
            Vector3.Distance(Machine.transform.position, Info.Target.position) > Info.DistDisengage)
        {
            Info.CancelTarget();
            return;
        }

        _timer -= Time.deltaTime;
        if (_timer <= 0f) UpdateGoal(false);
    }

    private void UpdateGoal(bool force)
    {
        Vector3 goal = (_anchor() + Info.Target.position) * 0.5f;
        if (NavMap.TryFindOpenSpot(Vector3Int.FloorToInt(goal), 4, out Vector3Int cell))
            goal = new Vector3(cell.x + 0.5f, cell.y, cell.z + 0.5f);

        if (!force && Vector3.Distance(goal, _goal) < GoalMoveThreshold)
        {
            _timer = GoalInterval;
            return;
        }

        PathingModule pathing = Module<PathingModule>();
        pathing.HomePosition = goal;
        pathing.SetTarget(PathingTarget.Home);
        _goal = goal;
        _timer = GoalInterval;
    }
}
