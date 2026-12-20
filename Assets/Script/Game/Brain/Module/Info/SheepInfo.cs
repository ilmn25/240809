[System.Serializable]
public class SheepInfo : PassiveInfo
{
    protected override void OnHit(Projectile projectile)
    {
        if (Machine is SheepMachine sheep)
            sheep.FleeFrom(projectile.SourceInfo);
    }
}
