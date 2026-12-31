using UnityEngine;

public struct ScalePop
{
    private const float DefaultDuration = 0.3f;

    private float _from;
    private float _duration;
    private float _elapsed;

    public ScalePop(float from)
    {
        _from = from;
        _duration = DefaultDuration;
        _elapsed = DefaultDuration;
    }

    public bool Active => _elapsed < _duration;

    public float Scale => Active ? Mathf.Lerp(_from, 1f, Helper.EaseOutBack(_elapsed / _duration)) : 1f;

    public void Restart(float from) => Restart(from, _duration);

    public void Restart(float from, float duration)
    {
        _from = from;
        _duration = Mathf.Max(0.01f, duration);
        _elapsed = 0f;
    }

    public void Cancel() => _elapsed = _duration;

    public void Advance(float deltaTime) => _elapsed = Mathf.Min(_duration, _elapsed + deltaTime);
}
