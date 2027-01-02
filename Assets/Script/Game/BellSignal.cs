using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class BellSignal
{
    private const int MaxBars = 4;

    private const int LogLines = 4;
    private const int PingLimit = 3;
    private const float PingWindow = 5f;
    private const float RateCooldown = 4f;
    private const float MinLatency = 0.3f;
    private const float MaxLatency = 1.1f;
    public const float AckResolveDelay = 0.2f;
    private const float TimeoutDelay = 0.6f;
    private const float MinDrift = 2.5f;
    private const float MaxDrift = 5.5f;
    private const float BaseSuccess = 0.25f;
    private const float SuccessPerBar = 0.16f;

    private const string Dim = "#9AA0A6";
    private const string Good = "#A5D6A7";
    private const string Bad = "#EF5350";
    private const string Warn = "#FFB74D";
    private const string Sky = "#8ECAE6";

    private static readonly List<string> Log = new List<string>();
    private static readonly List<float> SentAt = new List<float>();

    private static int _bars = 3;
    private static bool _menuSignal;
    private static float _nextDriftAt;
    private static float _rateLimitedUntil;
    private static float _ackAt;
    private static float _resolveAt;
    private static float _pendingAt;
    private static string _pendingLine;
    private static string _label;
    private static Action _onAck;
    private static bool _inFlight;
    private static bool _acked;
    private static bool _post;
    private static int _requestId;
    private static int _settleMs;
    private static float _settleDelay = AckResolveDelay;

    public static event Action Changed;

    public static bool RateLimited => Time.time < _rateLimitedUntil;

    public static bool InFlightPost => _inFlight && _post;

    public static bool Menu
    {
        get => _menuSignal;
        set
        {
            _menuSignal = value;
            if (value && _bars < MaxBars) _bars = MaxBars;
        }
    }

    public static void Reset(bool menu = false)
    {
        Log.Clear();
        SentAt.Clear();
        _menuSignal = menu;
        _bars = menu ? MaxBars : 3;
        _nextDriftAt = 0f;
        _rateLimitedUntil = 0f;
        _ackAt = 0f;
        _resolveAt = 0f;
        _pendingAt = 0f;
        _pendingLine = null;
        _label = null;
        _onAck = null;
        _inFlight = false;
        _acked = false;
        _post = false;
        _requestId = 0;
        _settleMs = 0;
        _settleDelay = AckResolveDelay;
        Changed?.Invoke();
    }

    public static void Update()
    {
        float now = Time.time;
        if (now >= _nextDriftAt) Drift(now);

        if (_pendingAt > 0f && now >= _pendingAt)
        {
            _pendingAt = 0f;
            AddLog(_pendingLine);
            _pendingLine = null;
        }

        if (_acked)
        {
            if (now < _resolveAt) return;
            _acked = false;
            _inFlight = false;
            Action onAck = _onAck;
            _onAck = null;
            onAck?.Invoke();
            return;
        }

        if (!_inFlight || now < _ackAt) return;
        Resolve(now);
    }

    public static void Cancel()
    {
        _pendingAt = 0f;
        _pendingLine = null;
        if (!_inFlight || _acked) return;
        _inFlight = false;
        _label = null;
        _onAck = null;
        AddLog($"<color={Dim}>499 Client Closed Request · The request was cancelled.</color>");
    }

    public static void Send(string label, Action onAck, string reject = null, bool post = false, float settleDelay = AckResolveDelay)
    {
        float now = Time.time;
        _pendingAt = 0f;
        _pendingLine = null;
        Log.Clear();
        SentAt.RemoveAll(t => now - t > PingWindow);
        float ackAt = now + UnityEngine.Random.Range(MinLatency, MaxLatency) * LatencyScale;
        int pingMs = Mathf.RoundToInt((ackAt - now) * 1000f);
        AddLog($"<color={Warn}>{(post ? "POST" : "GET")} {label} ({pingMs}ms)</color>");

        if (now < _rateLimitedUntil)
        {
            AddLog($"<color={Bad}>429 Too Many Requests · Too many pings, retry in {Mathf.CeilToInt((_rateLimitedUntil - now) * 1000f)}ms.</color>");
            return;
        }

        SentAt.Add(now);
        if (SentAt.Count > PingLimit)
        {
            _rateLimitedUntil = now + RateCooldown;
            _nextDriftAt = _rateLimitedUntil;
            _bars = 1;
            AddLog($"<color={Bad}>429 Too Many Requests · Too many pings, throttled for {Mathf.CeilToInt(RateCooldown * 1000f)}ms.</color>");
            return;
        }

        if (reject != null)
        {
            _pendingAt = ackAt;
            _pendingLine = $"<color={Bad}>400 Invalid Request · {reject}</color>";
            return;
        }

        if (_inFlight || _acked)
        {
            AddLog($"<color={Warn}>409 Conflict · A previous ping is still open.</color>");
            return;
        }

        _label = label;
        _onAck = onAck;
        _inFlight = true;
        _acked = false;
        _post = post;
        _requestId = post ? UnityEngine.Random.Range(1000000, 10000000) : 0;
        _settleMs = post ? Mathf.RoundToInt(settleDelay * 1000f) : 0;
        _settleDelay = settleDelay;
        _ackAt = ackAt;
    }

    public static string Text(int logLines = LogLines)
    {
        var sb = new StringBuilder(Header());
        for (int i = Mathf.Max(0, Log.Count - logLines); i < Log.Count; i++) sb.Append('\n').Append(Log[i]);
        return sb.ToString();
    }

    public static string Hud() => Header();

    private static string Header() => $"<color={Dim}>SIGNAL</color> {Bar()} <color={Dim}>{_bars}/{MaxBars}</color>";

    private static float LatencyScale => (MaxBars + 1 - _bars) / 3f;

    private static string Bar()
    {
        string color = _bars >= 3 ? Sky : _bars == 2 ? Warn : Bad;
        return $"<color={color}>{AsciiBar.Of(_bars, MaxBars, 8)}</color>";
    }

    private static void Drift(float now)
    {
        _nextDriftAt = now + UnityEngine.Random.Range(MinDrift, MaxDrift);
        if (RateLimited || _menuSignal) return;
        int next = _bars + (UnityEngine.Random.value < 0.5f ? -1 : 1);
        next = Mathf.Clamp(next, 1, MaxBars);
        if (next == _bars) return;
        _bars = next;
        Changed?.Invoke();
    }

    private static void Resolve(float now)
    {
        if (UnityEngine.Random.value > BaseSuccess + SuccessPerBar * _bars)
        {
            _inFlight = false;
            _label = null;
            _onAck = null;
            _bars = Mathf.Max(1, _bars - 1);
            _nextDriftAt = now + MinDrift;
            _pendingAt = now + TimeoutDelay;
            _pendingLine = $"<color={Bad}>504 Gateway Timeout · The response timed out.</color>";
            return;
        }
        _acked = true;
        _resolveAt = now + _settleDelay;
        _bars = Mathf.Min(MaxBars, _bars + 1);
        AddLog(_post
            ? $"<color={Good}>200 OK · ID {_requestId}, estimated time: {_settleMs} ms.</color>"
            : $"<color={Good}>200 OK · Data package received.</color>");
    }

    private static void AddLog(string line)
    {
        Log.Add(line);
        if (Log.Count > LogLines) Log.RemoveAt(0);
        Changed?.Invoke();
    }
}
