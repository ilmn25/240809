using UnityEngine;

[System.Serializable]
public class DivingBellInfo : ContainerInfo
{
    public int Quota;

    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
        Quota = Dive.BaseQuota;
    }

    public override void OnDestroy(MobInfo info)
    {
        Dive.Resolve();
        base.OnDestroy(info);
    }
}

public class DivingBellMachine : ChestMachine
{
    private const float CheckInterval = 0.5f;

    private DivingBellInfo BellInfo => (DivingBellInfo)Info;
    private float _checkTimer;

    public static Info CreateInfo()
    {
        int health = DiveMeta.BellHealthFor(DiveMeta.Inst?.BellArmor ?? 0);
        return new DivingBellInfo
        {
            Health = health,
            MaxHealth = health,
            Loot = ID.Null,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            Storage = new Storage(18),
            Quota = Dive.BaseQuota,
            SpawnsRubble = false,
            GlowOn = true,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        Dive.Bell = BellInfo;
    }

    public override void OnUpdate()
    {
        if (!Helper.IsHost() || Dive.Resolved) return;

        _checkTimer += Time.deltaTime;
        if (_checkTimer < CheckInterval) return;
        _checkTimer = 0f;

        bool partyDown = Save.Inst == null || !Save.Inst.players.Exists(p => !p.IsDelver && !p.Destroyed && p.Health > 0);
        bool bellDead = BellInfo.Health <= 0f;
        if (partyDown || bellDead) Dive.Resolve();
    }
}
