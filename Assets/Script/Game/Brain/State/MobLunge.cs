using System.Collections;
using UnityEngine;

/// <summary>A short telegraphed dash at the target. Hits anything in its path while it
/// travels, then hands control back to the mob's normal brain.</summary>
class MobLunge : MobState
{
    private const float TelegraphTime = 0.35f;
    private const float DashTime = 0.35f;
    private const float DashSpeed = 16f;
    private const int HitInterval = 8;

    private static readonly ProjectileInfo Impact = new ContactDamageProjectileInfo
    {
        Damage = 3,
        Knockback = 10,
        CritChance = 10,
        Radius = 0.8f,
    };

    private CoroutineTask _task;

    public override void OnEnterState()
    {
        Info.SpeedModifier = 0f;
        Info.PathingStatus = PathingStatus.Reached;
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipSwingTelegraph", 0, 0f);
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(Routine());
    }

    private IEnumerator Routine()
    {
        yield return new WaitForSeconds(TelegraphTime);
        if (Info.Target == null || Info.Target.Destroyed)
        {
            Finish();
            yield break;
        }

        Vector3 direction = Info.Target.position - Machine.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Info.GetDirection();
        else direction.Normalize();

        Module<PathingModule>().SetTarget(PathingTarget.None);
        Info.Animator.Play("EquipSwing", 0, 0f);
        Info.SpeedModifier = 1f;
        Audio.PlaySFX(SfxID.Noise, Machine.transform.position);

        float elapsed = 0f;
        int frame = 0;
        while (elapsed < DashTime)
        {
            Info.Direction = direction;
            Info.SpeedCurrent = DashSpeed;
            if (Helper.IsHost() && frame++ % HitInterval == 0)
                Projectile.Spawn(Machine.transform.position, Machine.transform.position + direction,
                    Impact, Info.targetHitboxType, Info);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Finish();
    }

    private void Finish()
    {
        Info.Direction = Vector3.zero;
        Info.SpeedCurrent = 0f;
        Info.Animator.Play("EquipIdle", 0, 0f);
        Machine.SetState<DefaultState>();
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.Direction = Vector3.zero;
        Info.SpeedModifier = 1f;
    }
}
