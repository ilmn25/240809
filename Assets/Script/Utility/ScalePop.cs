using UnityEngine;

public struct ScalePop
{
    private const float Duration = 0.3f;

    private float _from;
    private float _elapsed;

    public ScalePop(float from)
    {
        _from = from;
        _elapsed = Duration;
    }

    public bool Active => _elapsed < Duration;

    public float Scale => Active ? Mathf.Lerp(_from, 1f, Helper.EaseOutBack(_elapsed / Duration)) : 1f;

    public void Restart(float from)
    {
        _from = from;
        _elapsed = 0f;
    }

    public void Cancel() => _elapsed = Duration;

    public void Advance(float deltaTime) => _elapsed = Mathf.Min(Duration, _elapsed + deltaTime);
}
