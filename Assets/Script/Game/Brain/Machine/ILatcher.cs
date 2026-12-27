/// <summary>Implemented by an enemy that can latch onto a player. The latch itself is
/// owned by the victim's PlayerInfo, which tracks who is attached and calls Release
/// when the victim breaks free.</summary>
public interface ILatcher
{
    bool IsLatched { get; }

    /// <summary>Whether the victim loses control while this latch is attached.</summary>
    bool RestrainsVictim { get; }

    /// <summary>Host-side: attach to the player and ride them. False when refused.</summary>
    bool Latch(PlayerInfo target);

    /// <summary>Host-side: leave the victim after the latch was broken.</summary>
    void Release();
}
