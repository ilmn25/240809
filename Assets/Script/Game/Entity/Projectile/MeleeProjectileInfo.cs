using UnityEngine;
 
public abstract class MeleeProjectileInfo : ProjectileInfo
{
    public int Targets;

    protected MeleeProjectileInfo() { Class = ProjectileClass.Melee; }

    protected Vector3 SourcePosition(Projectile projectile) =>
        projectile.SourceInfo?.Machine.transform.position ?? projectile.transform.position;

}

public class SwingProjectileInfo : MeleeProjectileInfo
{ 
    public override void AI(Projectile projectile)
    { 
        Vector3 direction = (projectile.Destination - projectile.transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        Vector3 source = SourcePosition(projectile);
        Vector3 tip = projectile.transform.position + direction * Radius;
        Vector3 center = (source + tip) * 0.5f;
        float sweepRadius = Vector3.Distance(source, tip) * 0.5f;
        float halfLength = Mathf.Max(0f, Radius - sweepRadius);
        HitCapsule(projectile, center - right * halfLength, center + right * halfLength, sweepRadius, Targets);
        projectile.Delete();
    }
}

public class ThrustProjectileInfo : MeleeProjectileInfo
{
    public override void AI(Projectile projectile)
    {
        Vector3 origin = projectile.transform.position;
        Vector3 direction = (projectile.Destination - origin).normalized;
        HitCapsule(projectile, SourcePosition(projectile), origin + direction * Radius, Radius * 0.25f, Targets);
        projectile.Delete();
    }
}

public class ContactDamageProjectileInfo : ProjectileInfo
{ 
    public override void AI(Projectile projectile)
    {
        HitSphere(projectile, projectile.transform.position, Radius);
        projectile.Delete();
    }
}