using UnityEngine;

/// <summary>A thrown bottle of burning fuel. It arcs and rests like a grenade,
/// then shatters and sets everything flammable in its radius alight — no blast
/// damage, the fire does the work.</summary>
public class MolotovProjectileInfo : GrenadeProjectileInfo
{
    /// <summary>Radius of the ignited pool of fire.</summary>
    public float FireRadius = 3f;

    protected override void Detonate(Projectile projectile)
    {
        Vector3 position = projectile.transform.position;
        Audio.PlaySFX(SfxID.HitStone, position);
        SpriteDebris.Spawn(projectile.spriteRenderer, 3);
        if (Helper.IsHost())
        {
            Particle.Create(position, Particles.Fire, false);
            Particle.Create(position, Particles.Smoke, false);
        }
        FireRegistry.IgniteSphere(position, FireRadius, projectile.SourceInfo);
        projectile.Delete();
    }
}
