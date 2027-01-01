using System.Collections;
using UnityEngine;

public static class ScreenShake
{
    private const float DecayPower = 1.5f;

    private static float _speed;
    private static float _strength;
    private static float _duration;
    private static float _timeRemaining;

    public static Vector3 Offset { get; private set; }

    public static Vector3 SampleNoiseOffset(float speed, float strength, float ySeed = 0.73f, float zSeed = 1.13f)
    {
        float t = Time.time * Mathf.Max(0f, speed);
        Vector3 noise = new Vector3(
            Mathf.PerlinNoise(t, 0.37f) * 2f - 1f,
            Mathf.PerlinNoise(ySeed, t) * 2f - 1f,
            Mathf.PerlinNoise(t, zSeed) * 2f - 1f
        );
        return noise * Mathf.Max(0f, strength);
    }

    private const float CritSpeed = 80f;
    private const float CritStrength = 0.1f;
    private const float CritDuration = 0.12f;
    private const float NormalHitScale = 0.6f;
    private const float PreShakeSpeed = 90f;
    private const float PreShakeStrength = 0.5f;
    private const float PreShakeDuration = 0.35f;
    public const float PreShakeDelay = 1.5f;

    public static void Crit() => Shake(CritSpeed, CritStrength, CritDuration);

    public static void Kill() => Shake(80f, 0.15f, 0.15f);

    public static void Hit() => Shake(CritSpeed, CritStrength * NormalHitScale, CritDuration);

    public static void PreShake() => Shake(PreShakeSpeed, PreShakeStrength, PreShakeDuration);

    public static IEnumerator PreShakeSequence()
    {
        PreShake();
        yield return new WaitForSeconds(PreShakeDelay);
    }

    public static void Shake(float speed, float strength, float duration)
    {
        if (duration <= 0f || strength <= 0f) return;

        float remainingFraction = _duration > 0f ? _timeRemaining / _duration : 0f;
        _strength = Mathf.Max(_strength * remainingFraction, strength);
        _speed = Mathf.Max(0f, speed);
        _duration = Mathf.Max(duration, _timeRemaining);
        _timeRemaining = _duration;
    }

    public static IEnumerator Decay(float speed, float strength, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Shake(speed, strength * Mathf.Pow(1f - t, 2f), 0.12f);
            yield return null;
        }
    }

    public static void Update()
    {
        if (_timeRemaining <= 0f)
        {
            Offset = Vector3.zero;
            return;
        }

        _timeRemaining = Mathf.Max(0f, _timeRemaining - Time.deltaTime);
        float strength = _strength * Mathf.Pow(_timeRemaining / _duration, DecayPower);

        Offset = SampleNoiseOffset(_speed, strength);
    }
}
