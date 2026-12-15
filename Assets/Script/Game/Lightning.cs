using Mirror;
using UnityEngine;
using Random = UnityEngine.Random;

public struct LightningWarningMessage : NetworkMessage
{
    public Vector3 position;
    public float duration;
}

public static class Lightning
{
    private const float MinInterval = 6f;
    private const float MaxInterval = 12f;
    private const float StrikeRange = 30f;
    private const float RodRadius = 10f;
    private const float TargetRadius = 8f;
    private const float DamageRadius = 3f;
    private const int Damage = 25;
    private const float WarningTime = 1.5f;
    private const float WarnRadius = 4f;
    private const float TelegraphAngle = 12f;
    private const float TelegraphSpeed = 55f;

    // Seconds until the next strike; negative when none is scheduled.
    private static float _nextStrike = -1f;
    private static bool _warningActive;
    private static float _warningTime;
    private static Info _pendingTarget;
    private static Vector3 _pendingPosition;

    public static void RegisterHandlers()
    {
        NetworkClient.ReplaceHandler<LightningWarningMessage>(OnWarning, false);
    }

    public static void UnregisterHandlers()
    {
        NetworkClient.UnregisterHandler<LightningWarningMessage>();
    }

    /// <summary>Shows the bright screen flash that sells a lightning strike. Called
    /// by the host when it strikes and by clients when they receive the synced
    /// lightning particle.</summary>
    public static void Flash()
    {
        ScreenDamageFlash.FlashThunder();
        BarkModule.Thunder();
    }

    public static void Update()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;
        if (!Weather.Lightning)
        {
            _nextStrike = -1f;
            _warningActive = false;
            _pendingTarget = null;
            return;
        }

        if (_warningActive)
        {
            _warningTime -= Time.deltaTime;
            if (_warningTime > 0f) return;

            _warningActive = false;
            Vector3 impact = _pendingTarget is { Destroyed: false } ? _pendingTarget.position : _pendingPosition;
            _pendingTarget = null;
            Strike(impact, true);
            return;
        }

        if (_nextStrike < 0f) _nextStrike = Random.Range(MinInterval, MaxInterval);
        _nextStrike -= Time.deltaTime;
        if (_nextStrike > 0f) return;
        BeginWarning();
    }

    private static void BeginWarning()
    {
        _nextStrike = Random.Range(MinInterval, MaxInterval);

        PlayerInfo player = EntityDynamicLoad.RandomReadyPlayer();
        if (player == null) return;

        Vector3 spot = new Vector3(
            player.position.x + Random.Range(-StrikeRange, StrikeRange),
            player.position.y,
            player.position.z + Random.Range(-StrikeRange, StrikeRange));

        Info rod = EntityScan.FindNearest(spot, RodRadius, i => i.id == ID.LightningRod);
        if (rod != null)
        {
            Strike(rod.position, false);
            return;
        }

        Info target = EntityScan.FindNearest(spot, TargetRadius, IsStrikeable);
        if (target == null) return;

        _pendingTarget = target;
        _pendingPosition = target.position;
        _warningTime = WarningTime;
        _warningActive = true;

        Warn(_pendingPosition, WarningTime);
        if (NetworkServer.active)
            NetworkServer.SendToAll(new LightningWarningMessage
            {
                position = _pendingPosition,
                duration = WarningTime
            });
    }

    public static void Warn(Vector3 position, float duration)
    {
        EntityScan.ForEach(position, WarnRadius, IsStrikeable, info =>
            (info.Machine as StructureMachine)?.Sway(TelegraphAngle, duration, TelegraphSpeed));
    }

    private static void Strike(Vector3 position, bool dealDamage)
    {
        Vector3 impact = new Vector3(position.x, position.y + 0.1f, position.z);
        Particle.Create(impact, Particles.Lightning, false);
        Flash();
        ScreenShake.Shake(70f, 1.8f, 0.7f);
        Audio.PlaySFX(SfxID.Thunder, impact);

        if (!dealDamage) return;

        EntityScan.ForEach(impact, DamageRadius, IsStrikeable, info =>
        {
            if (info is not StructureInfo structure) return;
            structure.ApplyEnvironmentalDamage(Damage);
            info.Machine.GetModule<FlammableModule>()?.Ignite(null);
        });
    }

    private static bool IsStrikeable(Info info) =>
        info is StructureInfo { Destroyed: false } && info.Machine != null;

    private static void OnWarning(LightningWarningMessage message)
    {
        if (Helper.IsHost()) return;
        Warn(message.position, message.duration);
    }
}
