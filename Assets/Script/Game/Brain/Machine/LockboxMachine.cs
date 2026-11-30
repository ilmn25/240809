using UnityEngine;

/// <summary>A sturdy coin box. Works like a chest, but allies keep their coin purses in it
/// instead of carrying money around — see <see cref="PlayerMachine"/>'s loot storing.</summary>
public class LockboxMachine : ChestMachine
{
    public static Info CreateInfo()
    {
        return new ContainerInfo
        {
            Health = 500,
            Loot = ID.Lockbox,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            Storage = new Storage(9),
        };
    }
}
