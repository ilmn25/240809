using UnityEngine;

[System.Serializable]
public class CollectionBellInfo : ContainerInfo
{
    public BellDropPhase Phase;
    public float Remaining;

    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
    }
}

public class CollectionBellMachine : SummonBellMachine, IActionSecondaryInteract
{
    private const float SyncInterval = 0.25f;
    private const float MinDropSeconds = 7f;
    private const float MaxDropSeconds = 13f;
    private const float FirstWarningSeconds = 15f;
    private const float SecondWarningSeconds = 5f;

    private static readonly Color AnnouncementColor = new Color(1f, 0.86f, 0.45f);

    private float _syncTimer;
    private float _dropDelay;
    private bool _firstWarning;
    private bool _secondWarning;

    private CollectionBellInfo Bell => (CollectionBellInfo)Info;
    protected override BellDropPhase Phase { get => Bell.Phase; set => Bell.Phase = value; }
    protected override float DropDelay => _dropDelay > 0f ? _dropDelay : (_dropDelay = DropDelayFromUid());
    protected override float DropDuration => 0.4f;
    protected override float RemainingSeconds => Bell.Remaining;

    public static Info CreateInfo() => new CollectionBellInfo
    {
        Health = 500,
        MaxHealth = 500,
        Loot = ID.Null,
        SfxHit = SfxID.HitMetal,
        SfxDestroy = SfxID.HitMetal,
        Storage = new Storage(18),
        SpawnsRubble = false,
        GlowOn = true,
    };

    public override void OnStart()
    {
        base.OnStart();
        AddState(new InContainerState { Storage = ((ContainerInfo)Info).Storage });
        CollectionBell.Register(Bell);
        _syncTimer = 0f;
    }

    public override void Unload()
    {
        CollectionBell.Unregister(Bell);
        base.Unload();
    }

    public void OnActionSecondary(Info info)
    {
        if (IsCurrentState<DefaultState>()) SetState<InContainerState>();
        else SetState<DefaultState>();
        SwingFromInteraction();
    }

    protected override void OnLandedHost()
    {
        Bell.Remaining = CollectionBell.CountdownSeconds;
        _syncTimer = 0f;
        BroadcastState();
    }

    protected override void OnFinishingAscent()
    {
        if (!Dive.Resolved || Dive.LastExtracted) Dive.BankCargo();
    }

    protected override void UpdateLandedHost()
    {
        Bell.Remaining = Mathf.Max(0f, Bell.Remaining - Time.deltaTime);
        _syncTimer += Time.deltaTime;
        if (Bell.Remaining <= 0f)
        {
            _syncTimer = 0f;
            SetPhase(BellDropPhase.Ascending);
        }
        else if (_syncTimer >= SyncInterval)
        {
            _syncTimer = 0f;
            BroadcastState();
        }
    }

    protected override void OnPhaseEntered(BellDropPhase phase)
    {
        base.OnPhaseEntered(phase);
        if (phase != BellDropPhase.Landed) return;
        _firstWarning = false;
        _secondWarning = false;
        FloatingText.Say(Info, "Collection bell active. Thirty seconds. Load cargo.", AnnouncementColor);
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Bell.Phase != BellDropPhase.Landed) return;
        float remaining = Bell.Remaining;
        if (remaining <= 0f) return;
        if (!_firstWarning && remaining <= FirstWarningSeconds)
        {
            _firstWarning = true;
            Bark("Collection bell leaving in fifteen seconds.", AnnouncementColor);
        }
        if (!_secondWarning && remaining <= SecondWarningSeconds)
        {
            _secondWarning = true;
            Bark("Collection bell leaving in five seconds.", AnnouncementColor);
        }
    }

    private float DropDelayFromUid()
    {
        uint hash = 2166136261;
        string uid = Info.uid;
        for (int i = 0; i < uid.Length; i++)
        {
            hash ^= uid[i];
            hash *= 16777619;
        }
        return Mathf.Lerp(MinDropSeconds, MaxDropSeconds, (hash & 0xFFFF) / 65535f);
    }
}
