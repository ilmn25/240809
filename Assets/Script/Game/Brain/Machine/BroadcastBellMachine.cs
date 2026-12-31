using UnityEngine;

[System.Serializable]
public class BroadcastBellInfo : StructureInfo
{
    public BellDropPhase Phase;
    public bool FastAscent;

    public override void Initialize()
    {
        base.Initialize();
        PlayerBuilt = true;
        operationType = OperationType.None;
        threshold = 99;
        SpawnsRubble = false;
    }

    public override bool IsDismantlable => false;
    public override bool ShowsHealth => false;
}

public class BroadcastBellMachine : SummonBellMachine
{
    private const float DropDelaySeconds = 3f;
    private const float SpeechStartDelay = 1.4f;
    private const float LineGap = 1.2f;

    private static readonly Color BarkColor = new Color(1f, 0.86f, 0.45f);

    private static readonly string[] Instructions =
    {
        "Employee onboarding broadcast. This message is mandatory.",
        "The diving bell is your terminal. Pick a moon. The bell lands with you.",
        "At the diving bell, call an extraction bell. Fill it with salvage, not coworkers.",
        "It hauls up after sixty seconds, or when you surface. Extraction fee applies.",
        "Between dives, call the collection bell. Load it. Extract before landing.",
        "Unbanked cargo is not company property. Night belongs to hostile fauna.",
        "Meet quota before your days expire. Failure terminates your employment record.",
        "Try not to die. Replacements are expensive. You are not.",
    };

    private static readonly float[] LineStarts = BuildLineStarts();
    private static readonly float SpeechEnd = LineStarts[LineStarts.Length - 1] + LineReadTime(Instructions[Instructions.Length - 1]);

    private int _lineIndex = -1;

    private BroadcastBellInfo Bell => (BroadcastBellInfo)Info;
    protected override BellDropPhase Phase { get => Bell.Phase; set => Bell.Phase = value; }
    protected override bool FastAscent { get => Bell.FastAscent; set => Bell.FastAscent = value; }
    protected override float DropDelay => DropDelaySeconds;

    public static Info CreateInfo() => new BroadcastBellInfo
    {
        Health = 500,
        MaxHealth = 500,
        Loot = ID.Null,
        SfxHit = SfxID.HitMetal,
        SfxDestroy = SfxID.HitMetal,
        SpawnsRubble = false,
        GlowOn = true,
    };

    public override void OnStart()
    {
        base.OnStart();
        BroadcastBell.Register(Bell);
        _lineIndex = -1;
    }

    public override void Unload()
    {
        BroadcastBell.Unregister(Bell);
        base.Unload();
    }

    protected override void OnLandedHost() => BroadcastState();

    protected override void UpdateLandedHost()
    {
        if (PhaseTime < SpeechEnd) return;
        PullUp(false);
    }

    protected override void OnFinishingAscent() => BroadcastBell.Unregister(Bell);

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Phase == BellDropPhase.Landed)
            UpdateSpeech();
    }

    protected override void OnPhaseEntered(BellDropPhase phase)
    {
        base.OnPhaseEntered(phase);
        if (phase == BellDropPhase.Landed) _lineIndex = -1;
    }

    private void UpdateSpeech()
    {
        while (_lineIndex + 1 < Instructions.Length && PhaseTime >= LineStarts[_lineIndex + 1])
        {
            _lineIndex++;
            FloatingText.Say(Info, Instructions[_lineIndex], BarkColor);
        }
    }

    private static float LineReadTime(string line) => Mathf.Clamp(line.Length / 26f + 2.2f, 2.4f, 5.2f);

    private static float[] BuildLineStarts()
    {
        float[] starts = new float[Instructions.Length];
        float t = SpeechStartDelay;
        for (int i = 0; i < Instructions.Length; i++)
        {
            starts[i] = t;
            t += LineReadTime(Instructions[i]) + LineGap;
        }
        return starts;
    }
}
