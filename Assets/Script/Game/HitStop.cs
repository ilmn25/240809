using UnityEngine;

public static class HitStop
{
    private const float CritDuration = 0.045f;
    private const float KillDuration = 0.08f;
    private const float NormalTimeScale = 1f;

    private static float _timeRemaining;

    public static void Crit() => Hold(CritDuration);

    public static void Kill() => Hold(KillDuration);

    public static void Update()
    {
        if (_timeRemaining <= 0f) return;

        _timeRemaining = Mathf.Max(0f, _timeRemaining - Time.unscaledDeltaTime);
        if (_timeRemaining > 0f) return;

        Time.timeScale = NormalTimeScale;
    }

    private static void Hold(float duration)
    {
        if (duration <= 0f) return;

        _timeRemaining = Mathf.Max(_timeRemaining, duration);
        Time.timeScale = 0f;
    }
}
