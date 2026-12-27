using UnityEngine;

public class EggProjectileInfo : RangedProjectileInfo
{
    private const int ShardPieces = 7;

    protected override bool DropsAmmo => false;

    protected override int ShardGrid => ShardPieces;
}
