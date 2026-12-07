using System;

[Serializable]
public class VisitorInfo : EnemyInfo
{
    [NonSerialized] public PlayerInfo Mimic;

    protected override void OnHit(Projectile projectile)
    {
        if (Machine is VisitorMachine visitor)
            visitor.Enrage(projectile.SourceInfo);
    }
}
