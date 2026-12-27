using UnityEngine;

class MobPanic : MobState
{
    private const float RerollInterval = 0.8f;
    private float _nextReroll;

    private PlayerInfo Player => (PlayerInfo)Info;

    public override void OnEnterState()
    {
        Info.FaceTarget = false;
        Info.Target = null;
        Info.ActionType = IActionType.Follow;
        Reroll();
    }

    public override void OnUpdateState()
    {
        if (!Player.IsPanicked)
        {
            Info.CancelTarget();
            return;
        }

        if (Time.time >= _nextReroll || Info.PathingStatus != PathingStatus.Pending)
            Reroll();
    }

    private void Reroll()
    {
        _nextReroll = Time.time + RerollInterval;
        Module<PathingModule>().SetTarget(PathingTarget.Roam);
    }
}
