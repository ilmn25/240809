using UnityEngine;

/// <summary>A thrown explosive. It arcs with gravity, rests where it lands, then
/// detonates after a short fuse (or when its flight fuse runs out). The blast is
/// attributed to the thrower but spares them (no point-blank self-harm).
/// Per-flight state lives on the Projectile component (Velocity, LifeSpan,
/// FuseTimer) so the shared weapon info instance is safe for several grenades
/// in flight.</summary>
public class GrenadeProjectileInfo : RangedProjectileInfo
{
    /// <summary>Frames of ignored collision at spawn so the grenade can leave the
    /// thrower's hand before it starts checking the floor.</summary>
    public int SpawnGraceFrames = 3;
    /// <summary>Seconds between landing and detonation. 0 detonates on contact.</summary>
    public float FuseAfterLanding = 1.5f;
    /// <summary>Blast spawned where the grenade detonates.</summary>
    public ExplosionProjectileInfo Blast;

    public override void OnSpawn(Projectile projectile)
    {
        base.OnSpawn(projectile);
        // Toss it up a touch so it arcs over low obstacles, then gravity pulls it down.
        projectile.Velocity = projectile.Direction * Speed + Vector3.up * (Speed * 0.7f);
    }

    public override void AI(Projectile projectile)
    {
        // Already landed: run down the fuse, then blow.
        if (projectile.FuseTimer > 0f)
        {
            projectile.FuseTimer -= Time.deltaTime;
            if (projectile.FuseTimer <= 0f) Detonate(projectile);
            return;
        }

        // Flight fuse ran out -> detonate high instead of just fading away.
        if (projectile.LifeSpan > LifeSpan)
        {
            Detonate(projectile);
            return;
        }

        projectile.Velocity.y += Gravity * Time.deltaTime;
        projectile.transform.position += projectile.Velocity * Time.deltaTime;

        // Leave the thrower's hand before checking for collisions.
        if (projectile.LifeSpan < SpawnGraceFrames) return;

        int hitCount = Physics.OverlapSphereNonAlloc(projectile.transform.position, Radius, HitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            // Wall or floor -> land and start the fuse.
            if (Helper.IsInLayerMask(HitBuffer[i].gameObject, Main.MaskMap))
            {
                Land(projectile);
                return;
            }

            // Any creature (mob, player, structure) -> land and start the fuse. Skip the thrower.
            Machine machine = HitBuffer[i].GetComponent<Machine>();
            if (machine == null) continue;
            if (projectile.SourceInfo != null && machine == projectile.SourceInfo.Machine) continue;
            Land(projectile);
            return;
        }
    }

    /// <summary>Stop dead where it struck and light the landing fuse.</summary>
    private void Land(Projectile projectile)
    {
        projectile.Velocity = Vector3.zero;
        Audio.PlaySFX(SfxID.HitStone, projectile.transform.position);
        Particle.Create(projectile.transform.position, Particles.HitDust, false);
        if (Helper.IsHost()) Particle.Create(projectile.transform.position, Particles.Spark, false);
        SpriteDebris.Spawn(projectile.spriteRenderer, 3);

        if (FuseAfterLanding <= 0f)
            Detonate(projectile);
        else
            projectile.FuseTimer = FuseAfterLanding;
    }

    protected virtual void Detonate(Projectile projectile)
    {
        if (Blast != null)
        {
            // +forward so Direction isn't zero (avoids a LookRotation warning);
            // direction is irrelevant for an instant area blast.
            Projectile.Spawn(projectile.transform.position, projectile.transform.position + Vector3.forward, Blast, HitboxType.All, projectile.SourceInfo);
        }
        projectile.Delete();
    }
}
