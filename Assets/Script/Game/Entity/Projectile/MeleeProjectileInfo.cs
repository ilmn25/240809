using UnityEngine;
 
public abstract class MeleeProjectileInfo : ProjectileInfo
{
    public int Targets;

    protected MeleeProjectileInfo() { Class = ProjectileClass.Melee; }
}

public class SwingProjectileInfo : MeleeProjectileInfo
{ 
    public override void AI(Projectile projectile)
    { 
        Vector3 direction = (projectile.Destination - projectile.transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        Vector3 center = projectile.transform.position + direction * (Radius * 0.75f);
        HitCapsule(projectile, center - right * (Radius * 0.75f), center + right * (Radius * 0.75f), Radius * 0.25f, Targets);
        projectile.Delete();
    }
}

public class ThrustProjectileInfo : MeleeProjectileInfo
{
    public override void AI(Projectile projectile)
    {
        Vector3 origin = projectile.transform.position;
        Vector3 direction = (projectile.Destination - origin).normalized;
        HitCapsule(projectile, origin, origin + direction * Radius, Radius * 0.25f, Targets);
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