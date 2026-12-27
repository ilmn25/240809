using UnityEngine;

public class ScreamerMachine : GroundMobMachine
{
    private const float ScreamRadius = 9f;
    private const float ScreamCooldown = 6f;
    private const float PanicDuration = 3.5f;

    private float _nextScream;

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 18,
            DistAttack = 2,
            DistAlert = 10,
            DistDisengage = 16,
            DistRoam = 5,
            SpeedGround = 5,
            SpeedAir = 6,
            PathJump = 2,
            PathAir = 4,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobRoam());
        AddState(new MobHit());
        _nextScream = Time.time + ScreamCooldown;
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost() || Time.time < _nextScream) return;

        PlayerInfo target = EntityScan.FindNearestPlayer(transform.position, ScreamRadius,
            player => player != Main.PlayerInfo && player.Machine is PlayerMachine);
        if (target == null) return;

        _nextScream = Time.time + ScreamCooldown;
        Scream();
    }

    private void Scream()
    {
        if (Save.Inst?.players == null) return;

        Audio.PlaySFX(SfxID.Noise, transform.position);
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed || player == Main.PlayerInfo) continue;
            if (player.Machine is not PlayerMachine) continue;
            if (Vector3.Distance(player.position, transform.position) > ScreamRadius) continue;
            player.Panic(PanicDuration);
        }
    }
}
