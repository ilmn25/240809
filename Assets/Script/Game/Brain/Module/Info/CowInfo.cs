[System.Serializable]
public class CowInfo : PassiveInfo
{
    public bool Retaliating;

    protected override void OnHit(Projectile projectile)
    {
        base.OnHit(projectile);
        if (projectile.SourceInfo is not PlayerInfo player || player.controllerId == -1) return;

        Retaliating = true;
        if (Machine is CowMachine cow)
            cow.RallyHerd(player);
    }
}
