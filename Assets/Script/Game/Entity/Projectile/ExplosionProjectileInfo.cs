using UnityEngine;

public class ExplosionProjectileInfo : ProjectileInfo
{
    public bool SkipSource;
    /// <summary>Draw the fire burst. Smoke and dust always show.</summary>
    public bool SpawnFireParticles = true;
    /// <summary>Number of fire patches drawn at the blast.</summary>
    public int FireCount = 1;
    /// <summary>Radius the fire patches scatter across; 0 stacks them at the blast center.</summary>
    public float FireScatter;
    /// <summary>Particle splashed across the blast radius instead of fire.</summary>
    public Particles SplashParticle = Particles.None;
    /// <summary>Set flammable entities in the blast radius on fire.</summary>
    public bool Ignites;
    /// <summary>Only damage structures and blocks, never mobs or players.</summary>
    public bool EnvironmentOnly;
    /// <summary>Whether structure entities take environmental damage.</summary>
    public bool AffectsStructures = true;
    /// <summary>Whether worldgen structures (trees, boulders) take the blast despite the enemy-source immunity.</summary>
    public bool AffectsNatural;
    /// <summary>Whether company bells take environmental damage.</summary>
    public bool AffectsBells = true;
    /// <summary>Structure uid the blast must not damage (the blast's own source).</summary>
    public string IgnoreUid;
    public bool BreaksBlocks;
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
            if (SpawnFireParticles)
            {
                for (int i = 0; i < FireCount; i++)
                    Particle.Create(position + Scatter(FireScatter, 1.5f), Particles.Fire, false);
            }
            if (SplashParticle != Particles.None)
            {
                Particle.Create(position, SplashParticle, false);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * Radius * 0.6f;
                    Particle.Create(position + new Vector3(offset.x, 0.2f, offset.y), SplashParticle, false);
                }
            }
            Particle.Create(position, Particles.Smoke, false);
            Particle.Create(position, Particles.HitDust, false);
        }
        ScreenShake.Shake(ShakeSpeed, ShakeStrength, ShakeDuration);
        if (Flash) ScreenDamageFlash.FlashThunder();

        if (Helper.IsHost())
        {
            Collider[] buffer = new Collider[256];
            int hitCount = Physics.OverlapSphereNonAlloc(position, Radius, buffer);
            for (int i = 0; i < hitCount; i++)
            {
                if (SkipSource && projectile.SourceInfo != null && projectile.SourceInfo.Machine != null &&
                    projectile.SourceInfo.Machine.gameObject == buffer[i].gameObject)
                    continue;

                IActionPrimary target = buffer[i].GetComponent<IActionPrimary>();
                if (target == null) continue;
                Info info = ((Machine)target).GetModule<Info>();
                if (IgnoreUid != null && info.uid == IgnoreUid) continue;
                if (EnvironmentOnly && info is not StructureInfo) continue;
                if (!AffectsBells && info is DivingBellInfo or CollectionBellInfo or BroadcastBellInfo) continue;
                if (info is StructureInfo structure)
                {
                    if (!AffectsStructures) continue;
                    int damage = projectile.GetDamage(out bool crit);
                    structure.ApplyEnvironmentalDamage(damage, crit, projectile.SourceInfo, AffectsNatural);
                }
                else
                    info.OnHitInternal(projectile);
            }

            if (BreaksBlocks)
            {
                int blockDamage = projectile.GetDamage(out _);
                DamageBlocks(position, blockDamage);
            }

            if (Ignites)
                FireRegistry.IgniteSphere(position, Radius, projectile.SourceInfo);
        }

        projectile.Delete();
    }

    private static Vector3 Scatter(float radius, float height)
    {
        if (radius <= 0f) return Vector3.zero;
        Vector2 offset = Random.insideUnitCircle * radius;
        return new Vector3(offset.x, Random.Range(0f, height), offset.y);
    }

    private void DamageBlocks(Vector3 position, int damage)
    {
        if (damage <= 0) return;

        int radius = Mathf.CeilToInt(Radius);
        Vector3Int center = Vector3Int.FloorToInt(position);
        for (int dx = -radius; dx <= radius; dx++)
        for (int dy = -radius; dy <= radius; dy++)
        for (int dz = -radius; dz <= radius; dz++)
        {
            Vector3Int cell = center + new Vector3Int(dx, dy, dz);
            if (!World.IsInWorldBounds(cell)) continue;

            Vector3 cellCenter = new(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
            float distance = Vector3.Distance(position, cellCenter);
            if (distance > Radius) continue;
            if (Block.GetBlock(World.GetBlock(cell)) == null) continue;

            int scaled = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - 0.5f * distance / Radius)));
            BlockDamage.Damage(cell, scaled);
        }
    }
}