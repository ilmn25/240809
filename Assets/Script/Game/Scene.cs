using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class Scene 
{ 
    private const float ShakeDuration = 2f;
    private const float FadeOutDuration = 1f;
    private const float ShakeStartSpeed = 25f;
    private const float ShakeEndSpeed = 160f;
    private const float ShakeStartStrength = 0.04f;
    private const float ShakeEndStrength = 1.2f;
    private const float ShakeBangSpeed = 140f;
    private const float ShakeBangStrength = 0.6f;
    private const float ShakeBangDuration = 0.35f;
    private const float FadeShakeSpeedScale = 1.4f;
    private const float FadeShakeStrengthScale = 1.5f;
    private const float DiveFallRate = 600;
    private const float DeathFadeOutDuration = 3f;
    private const float DeathShakeScale = 1.5f;
    private const float DeathFloatGravity = 0.35f;
    private const float NoticeHoldTime = 2f;
    private const float BoardTimeout = 10f;
    private const float BoardWarnTime = 5f;
    private const string BoardNotice = "Please get on the platform within 10 seconds.";
    private const string BoardWarnNotice = "Please get on the platform within 5 seconds.";
    private const string CancelNotice = "Extraction cancelled. The party is not all aboard.";
    private const string BoardWarnBark = "I need to get on now!";
    private const string BoardGetOnBark = "Get on the platform!";
    private const string DiveNotice = "Please hold tight. Descent process initiated.";
    private const string ExtractionNotice = "Please hold tight. Extraction process initiated.";
    private const string DisposalNotice = "Please hold tight. Disposal process initiated.";
    private const string UpgradeNotice = "Please hold tight. Upgrade process initiated.";
    private static readonly Color NoticeColor = new Color(1f, 0.86f, 0.45f);

    private readonly struct FloatingPlayer
    {
        public readonly PlayerInfo Player;
        public readonly float Gravity;

        public FloatingPlayer(PlayerInfo player)
        {
            Player = player;
            Gravity = player.Gravity;
        }
    }

    public static Vector3Int PlayerChunkPosition;
    private static string[] _deathReport;
    private static bool _deathFallActive;
    private static readonly List<FloatingPlayer> _floatingPlayers = new List<FloatingPlayer>();
    private static Vector3Int _playerChunkPositionPrevious;
    private static readonly List<Vector3Int> PlayerChunks = new List<Vector3Int>();

    public static readonly int RenderRange = 1;
    public static readonly int LogicRange = 2; 
    public static readonly int RenderDistance = RenderRange * World.ChunkSize; 
    public static readonly int LogicDistance = LogicRange * World.ChunkSize;
    public static bool Busy;

    public static void SwitchWorld(GenType genType, Vector3Int? spawnPoint = null, bool fullSaveToClients = false, Action onSwitched = null, bool resetDestination = false)
    {  
        if (Busy) return;
        Busy = true;
        if (Save.Inst != null)
            foreach (PlayerInfo player in Save.Inst.players)
                player?.GrantWorldSwitchProtection();
        _ = new CoroutineTask(SwitchOut(genType, () => {
            Save.Inst.current = genType;
            if (resetDestination || Gen.Dictionary[genType].RegenerateOnVisit)
                World.Reset(genType);
            World world = World.Get(genType);
            if (spawnPoint.HasValue)
                world.SpawnPoint = spawnPoint.Value;
            Gen.GenerateAllFor(world);
            Start(false);
            onSwitched?.Invoke();
            if (!Helper.IsHost()) return;
            if (fullSaveToClients) SaveSync.BroadcastFullSave();
            else SaveSync.BroadcastWorldSwitch(genType);
        }));
    }

    /// <summary>Client-side: follow the host into a world it already sent via
    /// HostToClientWorldSwitchMessage. Does not regenerate the world.</summary>
    public static void SwitchWorldFromHost(GenType genType)
    {
        if (Busy || Save.Inst == null) return;
        Busy = true;
        PlayerSync.ResetClientScene();
        _ = new CoroutineTask(SwitchOut(genType, () =>
        {
            Save.Inst.current = genType;
            Start(false);
        }));
    }

    private static void PlacePlayersAt(Vector3 spawn)
    {
        foreach (PlayerInfo player in Save.Inst.players)
        {
            player.position = spawn;
            player.LastGroundPosition = spawn;
            if (player.Machine != null) player.Machine.transform.position = spawn;
        }
    }

    /// <summary>Ramps the screen shake up to a violent peak, keeps it escalating through the
    /// fade to black, then tears the old world down before running <paramref name="done"/>.</summary>
    private static IEnumerator SwitchOut(GenType genType, Action done)
    {
        bool leavingHub = World.IsHub;
        bool diveTransition = genType == GenType.Abyss || Save.Inst?.current == GenType.Abyss;
        bool falling = leavingHub && diveTransition;
        bool departure = diveTransition || (leavingHub && Save.Inst?.current == GenType.Port);
        string notice = departure ? (falling ? DiveNotice : ExtractionNotice)
            : leavingHub && Save.Inst?.current == GenType.Ship ? UpgradeNotice
            : null;
        if (notice != null) yield return DispatchNotice(notice);
        if (departure) yield return ScreenShake.PreShakeSequence();
        if (falling) StartFall();
        if (departure) Dive.DepartBells();
        yield return ShakeAndFadeOut(falling);
        yield return new WaitForSeconds(0.4f);
        if (departure && !falling) Dive.CaptureStowaways();
        World.UnloadWorld();
        GUIMain.OnGameEnd();
        Main.SceneMode = SceneMode.Menu;
        done();
    }

    /// <summary>Hub stays in the world, dives with the platform (no chain telegraph), then reveals the death screen.</summary>
    public static void DiveOutDeath(string[] report)
    {
        if (Busy) return;
        Busy = true;
        _deathReport = report;
        if (Save.Inst != null)
            foreach (PlayerInfo player in Save.Inst.players)
                player?.GrantWorldSwitchProtection();
        _ = new CoroutineTask(DiveOutDeathSequence());
    }

    private static IEnumerator DiveOutDeathSequence()
    {
        yield return DispatchNotice(DisposalNotice);
        yield return ScreenShake.PreShakeSequence();
        StartFall();
        if (Helper.IsHost()) BroadcastBell.PullUp(false);
        if (Dive.Bell?.Machine is DivingBellMachine divingBell) divingBell.StartChainShootUp();
        ReverseGravity();
        Environment.Force(EnvironmentType.Dim);
        _ = new CoroutineTask(DeathFallRumble());
        if (Settings.Inst.SkipTitleScreen)
        {
            ScreenFade.FadeOut(DeathFadeOutDuration);
            yield return new WaitForSeconds(DeathFadeOutDuration);
            StopDeathFall();
            Busy = false;
            GUIMain.GUIMenu?.ShowDeath(faded: true);
            yield break;
        }
        Busy = false;
        Intermission.ShowRunReport(_deathReport, DeathFadeOutDuration, () =>
        {
            StopDeathFall();
            GUIMain.GUIMenu?.ShowDeath(faded: true);
        });
    }

    private static IEnumerator DeathFallRumble()
    {
        _deathFallActive = true;
        yield return ScreenShake.Decay(ShakeBangSpeed, ShakeBangStrength * DeathShakeScale, ShakeBangDuration);
        float elapsed = 0f;
        while (_deathFallActive)
        {
            elapsed += Time.deltaTime;
            EscalateShake(elapsed, DeathShakeScale);
            SetFallEmission(elapsed, DeathFadeOutDuration);
            yield return null;
        }
    }

    private static void EscalateShake(float elapsed, float scale)
    {
        float t = Mathf.Clamp01(elapsed / ShakeDuration);
        ScreenShake.Shake(
            Mathf.Lerp(ShakeStartSpeed, ShakeEndSpeed, t * t) * scale,
            Mathf.Lerp(ShakeStartStrength, ShakeEndStrength, t * t * t) * scale,
            0.12f);
    }

    private static void ReverseGravity()
    {
        _floatingPlayers.Clear();
        if (Save.Inst == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            _floatingPlayers.Add(new FloatingPlayer(player));
            player.Gravity = DeathFloatGravity;
            player.IsGrounded = false;
        }
    }

    private static void StopDeathFall()
    {
        _deathFallActive = false;
        StopFall();
        foreach (FloatingPlayer floating in _floatingPlayers)
            if (floating.Player != null) floating.Player.Gravity = floating.Gravity;
        _floatingPlayers.Clear();
    }

    /// <summary>Host: rallies the party on the pad; the departure is cancelled unless everyone
    /// still standing is aboard within <see cref="BoardTimeout"/>.</summary>
    public static IEnumerator GatherPartyOnPlatform()
    {
        PartyBoarded = false;
        if (!Helper.IsHost() || Dive.Bell == null || !Ship.OnPlatform(Dive.Bell.position))
        {
            PartyBoarded = true;
            yield break;
        }
        PlayerMachine.RallyParty(Dive.Bell);
        Bark(BoardNotice);
        BarkAboard(BoardGetOnBark);
        float elapsed = 0f;
        bool warned = false;
        while (elapsed < BoardTimeout && !PartyOnPlatform())
        {
            elapsed += Time.deltaTime;
            if (!warned && elapsed >= BoardTimeout - BoardWarnTime)
            {
                warned = true;
                Bark(BoardWarnNotice);
                BarkStragglers(BoardWarnBark);
                BarkAboard(BoardGetOnBark);
            }
            yield return null;
        }
        PartyBoarded = PartyOnPlatform();
        if (PartyBoarded) yield break;
        PlayerMachine.ClearRally();
        Bark(CancelNotice);
    }

    public static bool PartyBoarded { get; private set; }

    private static void Bark(string text)
    {
        if (Dive.Bell != null) FloatingText.Say(Dive.Bell, text, NoticeColor);
    }

    private static void BarkStragglers(string text)
    {
        foreach (PlayerInfo player in Stragglers())
            player.Machine.GetModule<BarkModule>()?.Say(text, BarkModule.SiegeWarnColor);
    }

    /// <summary>AI party members already aboard bark at the ones still off the platform.</summary>
    private static void BarkAboard(string text)
    {
        if (PartyOnPlatform() || Save.Inst?.players == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed || player.Machine == null) continue;
            if (player == Main.PlayerInfo || player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (!Ship.OnPlatform(player.position)) continue;
            player.Machine.GetModule<BarkModule>()?.Say(text, BarkModule.SiegeWarnColor);
        }
    }

    private static bool PartyOnPlatform()
    {
        foreach (PlayerInfo player in Stragglers()) return false;
        return true;
    }

    private static IEnumerable<PlayerInfo> Stragglers()
    {
        if (Save.Inst?.players == null) yield break;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player == null || player.Destroyed || player.Machine == null) continue;
            if (player.PlayerStatus == PlayerStatus.Incapacitated) continue;
            if (Ship.OnPlatform(player.position)) continue;
            yield return player;
        }
    }

    private static IEnumerator ShakeAndFadeOut(bool falling)
    {
        yield return ScreenShake.Decay(ShakeBangSpeed, ShakeBangStrength, ShakeBangDuration);
        float elapsed = 0f;
        while (elapsed < ShakeDuration)
        {
            elapsed += Time.deltaTime;
            EscalateShake(elapsed, 1f);
            if (falling) SetFallEmission(elapsed);
            yield return null;
        }
        ScreenFade.FadeOut(FadeOutDuration);
        elapsed = 0f;
        while (elapsed < FadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FadeOutDuration);
            ScreenShake.Shake(
                Mathf.Lerp(ShakeEndSpeed, ShakeEndSpeed * FadeShakeSpeedScale, t),
                Mathf.Lerp(ShakeEndStrength, ShakeEndStrength * FadeShakeStrengthScale, t),
                0.12f);
            if (falling) SetFallEmission(ShakeDuration + elapsed);
            yield return null;
        }
        if (falling) StopFall();
    }

    private static void StartFall()
    {
        EnvParticle.SetRate(EnvParticles.Fall, 0f);
        EnvParticle.SetActive(EnvParticles.Fall, true);
    }

    private static void StopFall()
    {
        EnvParticle.SetRate(EnvParticles.Fall, 0f);
        EnvParticle.SetActive(EnvParticles.Fall, false);
    }

    private static void SetFallEmission(float elapsed, float fadeDuration = FadeOutDuration)
    {
        float progress = Mathf.Clamp01(elapsed / (ShakeDuration + fadeDuration));
        EnvParticle.SetRate(EnvParticles.Fall, DiveFallRate * Mathf.Pow(progress, 1.5f));
    }

    private static IEnumerator DispatchNotice(string text)
    {
        Bark(text);
        yield return new WaitForSeconds(NoticeHoldTime);
    }

    public static void SwitchSave(Save save)
    {
        if (Busy) return;
        Busy = true;
        new CoroutineTask(Quit(true)).Finished += _ => {
            Save.Set(save);
            Start(false);
        };
    }
    
    public static void LoadWorld(bool newGame = false)
    {  
        if (Busy) return;
        Busy = true;
        BroadcastBell.ResetPending();
        Start(true, newGame);
    }
    
    private static void Start(bool playIntro = false, bool newGame = false)
    {
        Tutorial.Reset();

        Dive.Reset();

        PlacePlayersAt(World.Inst.SpawnPoint);

        // Initialise NavMap before any chunk data is written into it.
        NavMap.Initialize();

        if (Helper.IsHost())
        {
            _playerChunkPositionPrevious = Vector3Int.down;
        }
        else
        {
            // Remote client: chunks come from the server.
            PlayerChunkPosition = World.GetChunkCoordinate(Save.Inst.players[0].position);
            _playerChunkPositionPrevious = PlayerChunkPosition;
            World.LoadWorld();
            Busy = false;

            World.Inst.PopulateNavMap();
        }
        Control.SetPlayer(0);
        if (Helper.IsHost())
        {
            Main.SceneMode = SceneMode.Game;
            Environment.Release();
            Busy = false;
            Intermission.Start(playIntro, playIntro && Save.Inst.current == GenType.Ship ? (System.Action)Server.PrintJoinPrompt : null, newGame);
        }
        Session.Start();
    }
    private static IEnumerator Quit(bool includePlayers)
    {     
        // Screen is already black from caller's FadeOut — don't fade again.
        yield return new WaitForSeconds(0.4f);
        if (includePlayers) Session.ReleasePlayers();
        World.UnloadWorld();
        GUIMain.OnGameEnd();
        Main.SceneMode = SceneMode.Menu;
    }
    public static void Update()
    {   
        if (!Main.Player) return;
        if (World.IsHub) RecoverFallenPlayers();
        PlayerChunkPosition = World.GetChunkCoordinate(Main.Player.transform.position);
        RefreshPlayerChunks();

        if (PlayerChunkPosition != _playerChunkPositionPrevious)
        {
            World.LoadWorld();
            _playerChunkPositionPrevious = PlayerChunkPosition;
        }
    }
    
    private static void RecoverFallenPlayers()
    {
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player?.Machine == null || player.Machine.transform.position.y >= DynamicInfo.FallBackY) continue;
            player.FallBackToGround();
        }
    }

    /// <summary>Is any player within <paramref name="distance"/> (world units) of the given chunk coordinate?</summary>
    public static bool AnyPlayerInChunkRange(Vector3 chunkCoord, float distance)
    {
        for (int i = 0; i < PlayerChunks.Count; i++)
        {
            Vector3Int playerChunk = PlayerChunks[i];
            if (chunkCoord.x >= playerChunk.x - distance && chunkCoord.x <= playerChunk.x + distance + 1 &&
                chunkCoord.y >= playerChunk.y - distance && chunkCoord.y <= playerChunk.y + distance + 1 &&
                chunkCoord.z >= playerChunk.z - distance && chunkCoord.z <= playerChunk.z + distance + 1)
                return true;
        }
        return false;
    }

    private static void RefreshPlayerChunks()
    {
        PlayerChunks.Clear();
        foreach (PlayerInfo player in Save.Inst.players)
            if (EntityDynamicLoad.IsReady(player))
                PlayerChunks.Add(World.GetChunkCoordinate(player.Machine.transform.position));
    }

    public static bool InPlayerChunkRange(Vector3 position, float distance)
    {
        return position.x >= PlayerChunkPosition.x - distance &&
               position.x <= PlayerChunkPosition.x + distance + 1 &&
               position.y >= PlayerChunkPosition.y - distance &&
               position.y <= PlayerChunkPosition.y + distance + 1 &&
               position.z >= PlayerChunkPosition.z - distance &&
               position.z <= PlayerChunkPosition.z + distance + 1;
    }
}