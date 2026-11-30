using UnityEngine;

public class ExplosionProjectileInfo : ProjectileInfo
{
    public bool SkipSource;
    /// <summary>Draw the fire burst. Smoke and dust always show.</summary>
    public bool SpawnFireParticles = true;
    /// <summary>Set flammable entities in the blast radius on fire.</summary>
    public bool Ignites;
    /// <summary>Flash the screen like a thunderclap.</summary>
    public bool Flash;
    public float ShakeSpeed = 80f;
    public float ShakeStrength = 0.4f;
    public float ShakeDuration = 0.5f;

    public override void OnSpawn(Projectile projectile)
    {
        Vector3 position = projectile.transform.position;
        Audio.PlaySFX(SfxID.Thunder, position);
        if (Helper.IsHost())
        {
            if (SpawnFireParticles) Particle.Create(position, Particles.Fire, false);
            Particle.Create(position, Particles.Smoke, false);
            Particle.Create(position, Particles.HitDust, false);
        }
        ScreenShake.Shake(ShakeSpeed, ShakeStrength, ShakeDuration);
        if (Flash) ScreenDamageFlash.FlashThunder();

        Collider[] buffer = new Collider[50];
        int hitCount = Physics.OverlapSphereNonAlloc(position, Radius, buffer);
        for (int i = 0; i < hitCount; i++)
        {
            if (SkipSource && projectile.SourceInfo != null && projectile.SourceInfo.Machine != null &&
                projectile.SourceInfo.Machine.gameObject == buffer[i].gameObject)
                continue;

            IActionPrimary target = buffer[i].GetComponent<IActionPrimary>();
            if (target == null) continue;
            Info info = ((Machine)target).GetModule<Info>();
            if (info is StructureInfo structure)
            {
                int damage = projectile.GetDamage(out bool crit);
                structure.ApplyEnvironmentalDamage(damage, crit);
            }
            else
                info.OnHitInternal(projectile);
        }

        if (Ignites)
            FireRegistry.IgniteSphere(position, Radius, projectile.SourceInfo);

        projectile.Delete();
    }
}