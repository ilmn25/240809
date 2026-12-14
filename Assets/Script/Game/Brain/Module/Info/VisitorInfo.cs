using System;

[Serializable]
public class VisitorInfo : EnemyInfo
{
    [NonSerialized] public PlayerInfo Mimic;
}
