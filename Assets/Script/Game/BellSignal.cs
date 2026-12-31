using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class BellSignal
{
    public const int MaxBars = 4;

    private const int FirstQueue = 200;
    private const int LogLines = 4;
    private const int PingLimit = 3;
    private const float PingWindow = 5f;
    private const float RateCooldown = 4f;
    private const float MinLatency = 0.7f;
    private const float MaxLatency = 2.4f;
    private const float AckResolveDelay = 0.4f;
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

    private static int _queue = FirstQueue;
    private static int _bars = 3;
    private static float _nextDriftAt;
    private static float _rateLimitedUntil;
    private static float _ackAt;
    private static float _resolveAt;
    private static string _label;
    private static Action _onAck;
    private static bool _inFlight;
    private static bool _acked;

    public static int Version { get; private set; }
    public static int Bars => _bars;
    public static bool RateLimited => Time.time < _rateLimitedUntil;

    public static void Reset()
    {
        Log.Clear();
        SentAt.Clear();
        _queue = FirstQueue;
        _bars = 3;
        _nextDriftAt = 0f;
        _rateLimitedUntil = 0f;
        _ackAt = 0f;
        _resolveAt = 0f;
        _label = null;
        _onAck = null;
        _inFlight = false;
        _acked = false;
        Version++;
    }

    public static void Update()
    {
        float now = Time.time;
        if (now >= _nextDriftAt) Drift(now);

        if (_acked)
        {
            if (now < _resolveAt) return;
            _acked = false;
            _inFlight = false;
            Action onAck = _onAck;
            _onAck = null;
            AddLog($"<color={Good}>{_label} · accepted</color>");
            onAck?.Invoke();
            return;
        }

        if (!_inFlight || now < _ackAt) return;
        Resolve(now);
    }

    public static void Cancel()
    {
        if (!_inFlight && !_acked) return;
        _inFlight = false;
        _acked = false;
        _label = null;
        _onAck = null;
        AddLog($"<color={Dim}>cancelled · queue {_queue - 1}</color>");
    }

    public static void Send(string label, Action onAck)
    {
        float now = Time.time;
        int queue = _queue;
        SentAt.RemoveAll(t => now - t > PingWindow);

        if (now < _rateLimitedUntil)
        {
            AddLog($"<color={Bad}>429 rate limited · queue {queue} · wait {Mathf.CeilToInt(_rateLimitedUntil - now)}s</color>");
            return;
        }

        SentAt.Add(now);
        if (SentAt.Count > PingLimit)
        {
            _rateLimitedUntil = now + RateCooldown;
            _nextDriftAt = _rateLimitedUntil;
            _bars = 1;
            AddLog($"<color={Bad}>429 rate limited · queue {queue} · throttled {Mathf.CeilToInt(RateCooldown)}s</color>");
            return;
        }

        if (_inFlight || _acked)
        {
            AddLog($"<color={Warn}>409 busy · queue {queue} · ping {queue - 1} still open</color>");
            return;
        }

        _queue++;
        _label = label;
        _onAck = onAck;
        _inFlight = true;
        _acked = false;
        _ackAt = now + UnityEngine.Random.Range(MinLatency, MaxLatency) * LatencyScale;
        AddLog($"<color={Dim}>> ping {queue} · {label}</color>");
    }

    public static string Text()
    {
        var sb = new StringBuilder();
        sb.Append($"<color={Dim}>SIGNAL</color> {Bar()}");
        sb.Append($" <color={Dim}>{_bars}/{MaxBars}</color>");
        if (RateLimited)
            sb.Append($" <color={Bad}>RATE LIMITED {Mathf.CeilToInt(_rateLimitedUntil - Time.time)}s</color>");
        else if (_inFlight || _acked)
            sb.Append($" <color={Warn}>CALLING · QUEUE {_queue - 1}</color>");
        foreach (string line in Log) sb.Append('\n').Append(line);
        return sb.ToString();
    }

    public static string Hud() => $"<color={Dim}>SIGNAL</color> {Bar()} <color={Dim}>{_bars}/{MaxBars}</color>";

    private static float LatencyScale => (MaxBars + 1 - _bars) / 3f;

    private static string Bar()
    {
        string color = _bars >= 3 ? Sky : _bars == 2 ? Warn : Bad;
        return $"<color={color}>{AsciiBar.Of(_bars, MaxBars, 8)}</color>";
    }

    private static void Drift(float now)
    {
        _nextDriftAt = now + UnityEngine.Random.Range(MinDrift, MaxDrift);
        if (RateLimited) return;
        int next = _bars + (UnityEngine.Random.value < 0.5f ? -1 : 1);
        next = Mathf.Clamp(next, 1, MaxBars);
        if (next == _bars) return;
        _bars = next;
        Version++;
    }

    private static void Resolve(float now)
    {
        int queue = _queue - 1;
        if (UnityEngine.Random.value > BaseSuccess + SuccessPerBar * _bars)
        {
            _inFlight = false;
            _label = null;
            _onAck = null;
            _bars = Mathf.Max(1, _bars - 1);
            _nextDriftAt = now + MinDrift;
            AddLog(UnityEngine.Random.value < 0.5f
                ? $"<color={Bad}>timeout · queue {queue} · no answer</color>"
                : $"<color={Bad}>503 · queue {queue} · no carrier</color>");
            return;
        }
        _acked = true;
        _resolveAt = now + AckResolveDelay;
        _bars = Mathf.Min(MaxBars, _bars + 1);
        AddLog($"<color={Good}>200 ack · queue {queue} · link up</color>");
    }

    private static void AddLog(string line)
    {
        Log.Add(line);
        if (Log.Count > LogLines) Log.RemoveAt(0);
        Version++;
    }
}
