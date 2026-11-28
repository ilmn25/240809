/// <summary>A flaming arrow. In addition to its arrow damage, it ignites whatever
/// it hits so it catches fire, except other players and friendly NPCs when the
/// source is friendly.</summary>
public class FlameProjectile : RangedProjectileInfo
{
    protected override void OnHitTarget(Projectile projectile, Machine target)
    {
        // Igniting applies the Burning status, which draws the flames itself.
        target.GetModule<FlammableModule>()?.Ignite(projectile.SourceInfo);
    }
}