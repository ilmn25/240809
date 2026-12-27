using UnityEngine;

public class RangedProjectileInfo : ProjectileInfo
{
    private const int SmallShardGrid = 2;
    private const int ChunkShardGrid = 3;
    private const float ChunkRadius = 0.25f;

    public int LifeSpan; 
    public int Penetration;
    public float Gravity;
    /// <summary>Launch on the steep high-angle solution so the shot arcs up and drops back
    /// down on the target instead of skimming straight at it.</summary>
    public bool HighArc;

    protected virtual void OnHitTarget(Projectile projectile, Machine target) { }

    protected virtual bool DropsAmmo => true;

    protected virtual int ShardGrid => Radius >= ChunkRadius ? ChunkShardGrid : SmallShardGrid;

    public override void OnSpawn(Projectile projectile)
    {
        projectile.Velocity = Gravity == 0f ? projectile.Direction * Speed : LaunchVelocity(projectile);
    }

    private Vector3 LaunchVelocity(Projectile projectile)
    {
        Vector3 delta = projectile.Destination - projectile.transform.position;
        Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
        float distance = horizontal.magnitude;
        if (distance < 0.5f) return projectile.Direction * Speed;

        float g = Mathf.Abs(Gravity);
        float speedSqr = Speed * Speed;
        float discriminant = speedSqr * speedSqr - g * (g * distance * distance + 2f * delta.y * speedSqr);
        float root = discriminant >= 0f ? Mathf.Sqrt(discriminant) : 0f;
        float angle = Mathf.Atan(discriminant < 0f
            ? 1f
            : (HighArc ? speedSqr + root : speedSqr - root) / (g * distance));

        return (horizontal / distance * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * Speed;
    }

    private void Land(Projectile projectile, Vector3 position)
    {
        SpriteDebris.Spawn(projectile.spriteRenderer, ShardGrid);
        if (Helper.IsHost() && Ammo != ID.Null && DropsAmmo) Entity.SpawnItem(Ammo, position);
        projectile.Delete();
    }

    public override void AI(Projectile projectile)
    {
        if (projectile.LifeSpan > LifeSpan)
        {
            projectile.Delete();
            return;
        }

        projectile.Velocity.y += Gravity * Time.deltaTime;
        projectile.transform.position += projectile.Velocity * Time.deltaTime;

        int hitCount = Physics.OverlapSphereNonAlloc(projectile.transform.position, Radius, HitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            if (Helper.IsInLayerMask(HitBuffer[i].gameObject, Main.MaskMap))
            {
                Vector3 hit = projectile.transform.position;
                Audio.PlaySFX(SfxID.HitStone, hit);
                Particle.Create(hit, Particles.Spark, false);
                Particle.Create(hit, Particles.HitDust, false);
                Land(projectile, hit - projectile.Direction.normalized * 0.5f);
                return;
            }

            IActionPrimary target = HitBuffer[i].GetComponent<IActionPrimaryAttack>();
            if (target == null || projectile.SourceInfo.Machine == (Machine)target) continue;

            Info targetInfo = ((Machine)target).GetModule<Info>();
            if (targetInfo.ApplyHit(projectile))
            {
                Particle.Create(projectile.transform.position, Particles.Spark, false);
                OnHitTarget(projectile, (Machine)target);
                Land(projectile, projectile.transform.position);
                return;
            }
        }
    }
}  