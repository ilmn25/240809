using UnityEngine;

/// <summary>Info for baby chicks. When a chick is attacked, it alerts nearby
/// hens and roosters, who turn on the attacker.</summary>
[System.Serializable]
public class ChickInfo : PassiveInfo
{
    private static readonly Collider[] RallyScanBuffer = new Collider[16];

    protected override void OnHit(Projectile projectile)
    {
        base.OnHit(projectile);

        // Only a human-driven player provokes the flock; an ally clipping a chick must not
        // start a party-wide fight.
        if (projectile.SourceInfo is not PlayerInfo player || player.controllerId == -1) return;

        int count = Physics.OverlapSphereNonAlloc(Machine.transform.position, DistAlert, RallyScanBuffer, Main.MaskEntity);
        for (int i = 0; i < count; i++)
        {
            if (RallyScanBuffer[i].TryGetComponent(out NestDwellerMachine guard) && guard.Info.Target is not PlayerInfo)
                guard.Chase(player);
        }
    }
}
