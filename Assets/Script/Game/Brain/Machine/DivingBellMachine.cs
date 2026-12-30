using UnityEngine;

[System.Serializable]
public class DivingBellInfo : ContainerInfo
{
    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
    }

    public override void OnDestroy(MobInfo info)
    {
        Dive.Fail();
        base.OnDestroy(info);
    }
}

public class DivingBellMachine : ChestMachine
{
    private const float CheckInterval = 0.5f;
    private const float ChainShuffleTime = 3.5f;
    private const float ChainShuffleAmplitude = 0.3f;
    private const float ChainShuffleSpeed = 22f;
    private static readonly Vector3 ChainOffset = new Vector3(0f, 1.6f, 0f);

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(164, 164, 196);

    private DivingBellInfo BellInfo => (DivingBellInfo)Info;
    private float _checkTimer;
    private float _chainShuffleTime;
    private Vector3 _chainLocalPosition = ChainOffset;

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
            SpawnsRubble = false,
            GlowOn = true,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        Dive.Bell = BellInfo;
        SetAttachment(Cache.LoadSprite("Sprite/Chain"), true, ChainOffset);
        _chainLocalPosition = ChainOffset;
        _chainShuffleTime = 0f;
    }

    public void StartChainShuffle() => _chainShuffleTime = ChainShuffleTime;

    public override void LateUpdate()
    {
        base.LateUpdate();
        AlignChainToOrbit();
    }

    private void AlignChainToOrbit()
    {
        if (AttachmentRenderer == null || !AttachmentRenderer.gameObject.activeSelf) return;
        Transform sprite = SpriteRenderer.transform;
        Quaternion orbit = ViewPort.CurrentRotation;
        Vector3 anchor = sprite.parent.TransformPoint(_spritePosition) + orbit * Vector3.Scale(sprite.localScale, _chainLocalPosition);
        AttachmentRenderer.transform.SetPositionAndRotation(anchor, orbit);
    }

    public override void OnUpdate()
    {
        UpdateChainShuffle();

        if (!Helper.IsHost() || Dive.Resolved) return;

        _checkTimer += Time.deltaTime;
        if (_checkTimer < CheckInterval) return;
        _checkTimer = 0f;

        bool partyDown = Save.Inst == null || !Save.Inst.players.Exists(p => !p.IsDelver && !p.Destroyed && p.Health > 0);
        bool bellDead = BellInfo.Health <= 0f;
        if (partyDown || bellDead) Dive.Fail();
    }

    private void UpdateChainShuffle()
    {
        if (_chainShuffleTime <= 0f) return;
        _chainShuffleTime -= Time.deltaTime;
        if (_chainShuffleTime <= 0f)
        {
            _chainLocalPosition = ChainOffset;
            return;
        }
        float decay = _chainShuffleTime / ChainShuffleTime;
        float y = ChainOffset.y - Mathf.Abs(Mathf.Sin(_chainShuffleTime * ChainShuffleSpeed)) * ChainShuffleAmplitude * decay;
        _chainLocalPosition = new Vector3(ChainOffset.x, y, ChainOffset.z);
    }
}
