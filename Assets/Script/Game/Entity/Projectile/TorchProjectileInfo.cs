using UnityEngine;

/// <summary>
/// A melee swing that, instead of dealing damage, ignites flammable entities
/// it touches (like a torch). Friendly fire never ignites other players or
/// friendly NPCs.
/// </summary>
public class TorchProjectileInfo : SwingProjectileInfo
{
    public TorchProjectileInfo() { Class = ProjectileClass.Melee; }

    public override void AI(Projectile projectile)
    {
        Vector3 direction = (projectile.Destination - projectile.transform.position).normalized;
        Vector3 center = projectile.transform.position + direction * (Radius * 0.5f);
        ForEachMachine(projectile, center, Radius / 2, (machine, _) =>
        {
            Info target = machine.GetModule<Info>();
            FlammableModule flammable = machine.GetModule<FlammableModule>();
            if (flammable != null && flammable.Ignite(projectile.SourceInfo))
                Audio.PlaySFX(SfxID.Sword, machine.transform.position);
            target.OnHitInternal(projectile);
        });
        projectile.Delete();
    }
}
