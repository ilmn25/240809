using UnityEngine;

public enum BroadcastBellPhase : byte { Idle, Dropping, Landed, Ascending }

[System.Serializable]
public class BroadcastBellInfo : StructureInfo
{
    public BroadcastBellPhase Phase;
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

public class BroadcastBellMachine : BellMachine
{
    private const float DropDuration = 0.9f;
    private const float DropHeight = 14f;
    private const float AscendDuration = 1.3f;
    private const float FastAscendDuration = 0.45f;
    private const float AscendHeight = 22f;
    private const float LandShakeSpeed = 120f;
    private const float LandShakeStrength = 0.55f;
    private const float LandShakeDuration = 0.6f;
    private const float AscendShakeSpeed = 70f;
    private const float AscendShakeStrength = 0.3f;
    private const float AscendShakeDuration = 0.3f;
    private const float FastAscendShakeSpeed = 140f;
    private const float FastAscendShakeStrength = 0.65f;
    private const float FastAscendShakeDuration = 0.5f;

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

    private static readonly float[] LineEnds = BuildLineEnds();

    private float _phaseTime;
    private BroadcastBellPhase _seenPhase;
    private int _lineIndex;

    private BroadcastBellInfo Bell => (BroadcastBellInfo)Info;
    private float AscendDurationForPhase => Bell.FastAscent ? FastAscendDuration : AscendDuration;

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
        if (Bell.Phase == BroadcastBellPhase.Idle)
            Bell.Phase = BroadcastBellPhase.Dropping;
        BroadcastBell.Register(Bell);
        _seenPhase = BroadcastBellPhase.Idle;
        _phaseTime = 0f;
        _lineIndex = 0;
    }

    public override void Unload()
    {
        BroadcastBell.Unregister(Bell);
        base.Unload();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost()) return;

        switch (Bell.Phase)
        {
            case BroadcastBellPhase.Dropping:
                if (_phaseTime < DropDuration) break;
                Bell.Phase = BroadcastBellPhase.Landed;
                BroadcastBellSync.Broadcast(Bell);
                break;

            case BroadcastBellPhase.Landed:
                if (_phaseTime < LineEnds[LineEnds.Length - 1]) break;
                PullUp(false);
                break;

            case BroadcastBellPhase.Ascending:
                if (_phaseTime < AscendDurationForPhase) break;
                FinishAscent();
                break;
        }
    }

    public override void LateUpdate()
    {
        if (_seenPhase != Bell.Phase)
        {
            _seenPhase = Bell.Phase;
            _phaseTime = 0f;
            OnPhaseEntered(Bell.Phase);
        }
        _phaseTime += Time.deltaTime;
        if (Bell.Phase == BroadcastBellPhase.Landed)
            UpdateSpeech();
        base.LateUpdate();
    }

    public void PullUp(bool fast)
    {
        if (!Helper.IsHost() || Bell.Phase == BroadcastBellPhase.Ascending) return;
        Bell.Phase = BroadcastBellPhase.Ascending;
        Bell.FastAscent = fast;
        BroadcastBellSync.Broadcast(Bell);
    }

    protected override Vector3 SpriteOffset
    {
        get
        {
            switch (Bell.Phase)
            {
                case BroadcastBellPhase.Dropping:
                    float drop = Mathf.Clamp01(_phaseTime / DropDuration);
                    return new Vector3(0f, DropHeight * (1f - drop * drop), 0f);
                case BroadcastBellPhase.Ascending:
                    float rise = Mathf.Clamp01(_phaseTime / AscendDurationForPhase);
                    return new Vector3(0f, AscendHeight * rise * rise, 0f);
                default:
                    return Vector3.zero;
            }
        }
    }

    private void UpdateSpeech()
    {
        while (_lineIndex + 1 < Instructions.Length && _phaseTime >= LineEnds[_lineIndex])
        {
            _lineIndex++;
            FloatingText.Say(Info, Instructions[_lineIndex], BarkColor);
        }
    }

    private void OnPhaseEntered(BroadcastBellPhase phase)
    {
        switch (phase)
        {
            case BroadcastBellPhase.Landed:
                Audio.PlaySFX(SfxID.Thunder, transform.position);
                ScreenShake.Shake(LandShakeSpeed, LandShakeStrength, LandShakeDuration);
                _lineIndex = 0;
                FloatingText.Say(Info, Instructions[0], BarkColor);
                break;

            case BroadcastBellPhase.Ascending:
                Audio.PlaySFX(SfxID.Thunder, transform.position);
                if (Bell.FastAscent)
                    ScreenShake.Shake(FastAscendShakeSpeed, FastAscendShakeStrength, FastAscendShakeDuration);
                else
                    ScreenShake.Shake(AscendShakeSpeed, AscendShakeStrength, AscendShakeDuration);
                break;
        }
    }

    private void FinishAscent()
    {
        BroadcastBell.Unregister(Bell);
        if (World.IsInWorldBounds(Info.position))
            World.Inst[World.GetChunkCoordinate(Info.position)].StaticEntity.Remove(Info);
        Info.Destroy();
    }

    private static float[] BuildLineEnds()
    {
        float[] ends = new float[Instructions.Length];
        float total = 0f;
        for (int i = 0; i < Instructions.Length; i++)
        {
            total += Mathf.Clamp(Instructions[i].Length / 26f + 2.2f, 2.4f, 5.2f);
            ends[i] = total;
        }
        return ends;
    }
}
