using UnityEngine;

public enum BroadcastBellScript : byte { Instructions, BellDestroyed, QuotaDeadline }
public enum BroadcastBellVerdict : byte { None, Met, Unmet }

[System.Serializable]
public class BroadcastBellInfo : StructureInfo
{
    public BellDropPhase Phase;
    public BroadcastBellScript Script;
    public BroadcastBellVerdict Verdict;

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
    private const float QuotaBellDropGap = 1.5f;
    private const float VerdictDelaySeconds = 4f;

    private static readonly Color BarkColor = new Color(1f, 0.86f, 0.45f);

    private static readonly string[] Instructions =
    {
        "Employee onboarding broadcast. This message is mandatory.",
        "The diving bell is your terminal. Pick a destination. The bell lands with you.",
        "At the diving bell, call a collection bell. Fill it with salvage, not coworkers.",
        "It hauls up on its own and banks the cargo at a fee.",
        "Between dives, call the collection bell. Load it before it leaves.",
        "Unbanked cargo is not company property. Night belongs to hostile fauna.",
        "Meet quota before your days expire. Failure terminates your employment record.",
        "Try not to die. Replacements are expensive. You are not.",
    };

    private static readonly string[] DestroyedReport =
    {
        "Diving bell destroyed. Your payout has been docked fifty percent. This incident will be noted.",
    };

    private static readonly string[] QuotaDeadlineLines =
    {
        "Final landing notice. Your quota is not met.",
        "Load the three collection bells with loot. They depart in one minute.",
        "Meet quota before then, or your employment record is terminated.",
    };

    private const string QuotaMetLine = "Quota met. Your employment record survives. Proceed to the landing.";
    private const string QuotaUnmetLine = "Quota unmet. Your employment is terminated.";

    private static readonly (float Seconds, string Line)[] QuotaCountdown =
    {
        (45f, "Forty-five seconds."),
        (30f, "Thirty seconds. Load the collection bells."),
        (15f, "Fifteen seconds."),
        (10f, "Ten seconds. The collection bells are leaving."),
    };

    private int _lineIndex = -1;
    private int _quotaBellsDropped;
    private int _quotaCountdownIndex;
    private bool _verdictSpoken;
    private float _verdictAt = -1f;
    private float _verdictEnd;
    private string[] _lines;
    private float[] _lineStarts;
    private float _speechEnd;

    private BroadcastBellInfo Bell => (BroadcastBellInfo)Info;
    protected override BellDropPhase Phase { get => Bell.Phase; set => Bell.Phase = value; }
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
        Script = BroadcastBell.PendingScript,
    };

    public override void OnStart()
    {
        base.OnStart();
        BroadcastBell.Register(Bell);
        _lines = Bell.Script switch
        {
            BroadcastBellScript.BellDestroyed => DestroyedReport,
            BroadcastBellScript.QuotaDeadline => QuotaDeadlineLines,
            _ => Instructions,
        };
        _lineStarts = BuildLineStarts(_lines);
        _speechEnd = _lineStarts[_lineStarts.Length - 1] + LineReadTime(_lines[_lines.Length - 1]);
    }

    public override void Unload()
    {
        BroadcastBell.Unregister(Bell);
        base.Unload();
    }

    protected override void OnLandedHost() => BroadcastState();

    protected override void UpdateLandedHost()
    {
        if (Bell.Script == BroadcastBellScript.QuotaDeadline)
        {
            UpdateQuotaDeadlineHost();
            return;
        }
        if (PhaseTime < _speechEnd) return;
        PullUp();
    }

    private void UpdateQuotaDeadlineHost()
    {
        DropQuotaBells();
        if (Bell.Verdict == BroadcastBellVerdict.None)
        {
            if (PhaseTime < _speechEnd) return;
            if (CollectionBell.HasQuotaDeadlineBell)
            {
                _verdictAt = -1f;
                return;
            }
            if (_verdictAt < 0f) _verdictAt = PhaseTime + VerdictDelaySeconds;
            if (PhaseTime < _verdictAt) return;
            Bell.Verdict = Save.Inst.QuotaProgress >= Save.Inst.Quota
                ? BroadcastBellVerdict.Met
                : BroadcastBellVerdict.Unmet;
            if (Bell.Verdict == BroadcastBellVerdict.Met) Save.Inst.CompleteDay();
            BroadcastState();
            return;
        }
        if (PhaseTime < _verdictEnd) return;
        if (Bell.Verdict == BroadcastBellVerdict.Unmet)
        {
            Dive.QuotaDeadlineFailed();
            return;
        }
        PullUp();
    }

    private void DropQuotaBells()
    {
        while (_quotaBellsDropped < QuotaDeadlineLines.Length &&
               PhaseTime >= SpeechStartDelay + _quotaBellsDropped * QuotaBellDropGap)
        {
            CollectionBell.HostSpawnQuotaBell(_quotaBellsDropped);
            _quotaBellsDropped++;
        }
    }

    protected override void OnFinishingAscent() => BroadcastBell.OnFinished(Bell);

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Phase != BellDropPhase.Landed) return;
        UpdateSpeech();
        UpdateQuotaCountdown();
        UpdateVerdictSpeech();
    }

    protected override void OnPhaseEntered(BellDropPhase phase)
    {
        base.OnPhaseEntered(phase);
        if (phase != BellDropPhase.Landed) return;
        _lineIndex = -1;
        _quotaBellsDropped = 0;
        _quotaCountdownIndex = 0;
        _verdictSpoken = false;
        _verdictAt = -1f;
        _verdictEnd = 0f;
    }

    private void UpdateQuotaCountdown()
    {
        if (Bell.Script != BroadcastBellScript.QuotaDeadline) return;
        if (!CollectionBell.HasQuotaDeadlineBell) return;
        float remaining = CollectionBell.Countdown;
        if (remaining <= 0f) return;
        while (_quotaCountdownIndex < QuotaCountdown.Length &&
               remaining <= QuotaCountdown[_quotaCountdownIndex].Seconds)
        {
            Bark(QuotaCountdown[_quotaCountdownIndex].Line, BarkColor);
            _quotaCountdownIndex++;
        }
    }

    private void UpdateVerdictSpeech()
    {
        if (Bell.Verdict == BroadcastBellVerdict.None || _verdictSpoken) return;
        _verdictSpoken = true;
        bool met = Bell.Verdict == BroadcastBellVerdict.Met;
        string line = met ? QuotaMetLine : QuotaUnmetLine;
        _verdictEnd = PhaseTime + LineReadTime(line);
        Bark(line, met ? BarkColor : BarkModule.WarnColor);
        if (met) BarkModule.QuotaMet();
    }

    private void UpdateSpeech()
    {
        while (_lineIndex + 1 < _lines.Length && PhaseTime >= _lineStarts[_lineIndex + 1])
        {
            _lineIndex++;
            Bark(_lines[_lineIndex], BarkColor);
        }
    }

    private static float LineReadTime(string line) => Mathf.Clamp(line.Length / 26f + 2.2f, 2.4f, 5.2f);

    private static float[] BuildLineStarts(string[] lines)
    {
        float[] starts = new float[lines.Length];
        float t = SpeechStartDelay;
        for (int i = 0; i < lines.Length; i++)
        {
            starts[i] = t;
            t += LineReadTime(lines[i]) + LineGap;
        }
        return starts;
    }
}
