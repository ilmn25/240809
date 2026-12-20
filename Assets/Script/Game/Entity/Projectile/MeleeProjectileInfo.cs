using UnityEngine;
 
public abstract class MeleeProjectileInfo : ProjectileInfo
{
    public int Targets;

    protected MeleeProjectileInfo() { Class = ProjectileClass.Melee; }

    protected void HitMelee(Projectile projectile, Vector3 start, Vector3 end, float capsuleRadius)
    {
        Vector3 pointBlank = projectile.SourceInfo?.Machine.transform.position ?? projectile.transform.position;
        HitCapsuleAndSphere(projectile, start, end, capsuleRadius, pointBlank, Radius * 0.5f, Targets);
    }
}

public class SwingProjectileInfo : MeleeProjectileInfo
{ 
    public override void AI(Projectile projectile)
    { 
        Vector3 direction = (projectile.Destination - projectile.transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        Vector3 center = projectile.transform.position + direction * (Radius * 0.75f);
        HitMelee(projectile, center - right * (Radius * 0.75f), center + right * (Radius * 0.75f), Radius * 0.25f);
        projectile.Delete();
    }
}

public class ThrustProjectileInfo : MeleeProjectileInfo
{
    public override void AI(Projectile projectile)
    {
        Vector3 origin = projectile.transform.position;
        Vector3 direction = (projectile.Destination - origin).normalized;
        HitMelee(projectile, origin, origin + direction * Radius, Radius * 0.25f);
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