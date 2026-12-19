using UnityEngine;
 
public abstract class MeleeProjectileInfo : ProjectileInfo
{
    private const float MissLeniencyChance = 0.1f;

    public int Targets;

    protected MeleeProjectileInfo() { Class = ProjectileClass.Melee; }

    protected void TryMissLeniency(Projectile projectile)
    {
        if (!Helper.IsHost()) return;
        if (projectile.SourceInfo is not PlayerInfo player || player.SwingConnected) return;
        if (Damage <= 0) return;

        Vector3 origin = player.Machine.transform.position;
        float reach = player.DistAttack;
        Info enemy = EntityScan.FindNearest(origin, reach + 1f, info => IsForwardEnemy(info, origin, player));
        if (enemy == null) return;

        Vector3 enemyPosition = enemy.Machine.transform.position;
        if (Vector3.SqrMagnitude(enemyPosition - origin) <= reach * reach) return;
        if (UnityEngine.Random.value >= MissLeniencyChance) return;

        enemy.ApplyHit(projectile);
    }

    private static bool IsForwardEnemy(Info info, Vector3 origin, PlayerInfo player)
    {
        if (info is not EnemyInfo enemy || enemy.Destroyed || enemy.Health <= 0) return false;

        Vector3 to = enemy.Machine.transform.position - origin;
        to.y = 0f;
        return Vector3.Dot(to.normalized, player.GetDirection()) > 0f;
    }
}

public class SwingProjectileInfo : MeleeProjectileInfo
{ 
    public override void AI(Projectile projectile)
    { 
        Vector3 direction = (projectile.Destination - projectile.transform.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
        Vector3 center = projectile.transform.position + direction * (Radius * 0.75f);
        HitCapsule(projectile, center - right * (Radius * 0.75f), center + right * (Radius * 0.75f), Radius * 0.25f, Targets);
        TryMissLeniency(projectile);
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
        TryMissLeniency(projectile);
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