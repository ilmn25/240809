using UnityEngine;

public class HiveMachine : SpawnerStructureMachine
{
    private const int AlarmSpawns = 2;
    private const float AlarmCooldown = 4f;

    private float _nextAlarmTime;

    protected override int MaxUnits => 2;
    protected override int MaxExtraUnits => 4;
    protected override bool SpawnsHostiles => true;

    public static Info CreateInfo() => CreateSpawnerInfo(80, ID.Hive);

    public void Alarm(Info attacker)
    {
        if (!Helper.IsHost() || attacker == null || attacker.Destroyed) return;
        if (Time.time < _nextAlarmTime) return;
        _nextAlarmTime = Time.time + AlarmCooldown;
        for (int i = 0; i < AlarmSpawns; i++)
        {
            Info unit = SpawnExtraUnit();
            if (unit == null) break;
            if (unit.Machine is HornetMachine hornet)
                hornet.SwarmOn(attacker);
        }
    }

    protected override Info SpawnUnit(int index)
        => Entity.Spawn(ID.Hornet, Vector3Int.FloorToInt(transform.position));
}
