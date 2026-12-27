using UnityEngine;

public class AllyLatcherMachine : LatcherMachine
{
    protected override void UpdateLatchTarget() =>
        UpdateThreat(info => info is PlayerInfo player && player != Main.PlayerInfo && !player.IsDelver);
}
