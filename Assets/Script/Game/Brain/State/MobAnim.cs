using System.Collections;
using UnityEngine;

public static class MobAnim
{
    public const string IdleClip = "EquipIdle";
    public const string SwingTelegraphClip = "EquipSwingTelegraph";
    public const string SwingClip = "EquipSwing";
    public const string SwingCooldownClip = "EquipSwingCooldown";
    public const string ShootClip = "EquipShoot";
    public const string ReloadClip = "EquipReload";
    public const string ConsumeClip = "EquipConsume";
    public const string CraftClip = "EquipCraft";
    public const string HitClip = "Hit";

    private const float WaitTimeout = 3f;

    public static void Play(Animator animator, string clip, float speed = 1f)
    {
        animator.speed = speed;
        animator.Play(clip, 0, 0f);
    }

    public static void Idle(Animator animator)
    {
        animator.speed = 1f;
        animator.Play(IdleClip, 0, 0f);
    }

    public static bool IsDone(Animator animator, string clip)
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName(clip) && state.normalizedTime >= 1f;
    }

    public static IEnumerator Wait(Animator animator, string clip, System.Action onStart = null, bool cancelIfInterrupted = false)
    {
        animator.Play(clip, 0, 0f);
        onStart?.Invoke();
        yield return null;
        float remaining = WaitTimeout;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        while (remaining > 0f)
        {
            if (state.IsName(clip) && state.normalizedTime >= 1f) yield break;
            if (cancelIfInterrupted && !state.IsName(clip)) yield break;
            remaining -= Time.deltaTime;
            yield return null;
            state = animator.GetCurrentAnimatorStateInfo(0);
        }
    }
}
