using System.Collections;
using UnityEngine;

/// <summary>Start-of-game intermission: dims the world, shows the intro dialogue
/// while generating worlds over frames, then loads the map in and reveals the
/// game. Blocks game input and hides the HUD while active.</summary>
public static class Intermission
{
    public static bool Active;
    public static bool Busy;

    public static bool Blocking => Active || Busy;

    private const float LandFadeDuration = 3f;
    private const float LandFadeDelay = 0.5f;
    private const float LandShakeDuration = 1.8f;
    private const float LandShakeSpeed = 160f;
    private const float LandShakeStrength = 2.5f;

    public static void Start(bool playIntro = false, System.Action onLanded = null, bool newGame = false)
    {
        Busy = true;
        Weather.Stop();
        new CoroutineTask(Play(playIntro, onLanded, newGame));
    }

    public static void ShowRunReport(string[] report, float fadeOutDuration, System.Action onDone)
    {
        Busy = true;
        new CoroutineTask(PlayRunReport(report, fadeOutDuration, onDone));
    }

    private static IEnumerator PlayRunReport(string[] report, float fadeOutDuration, System.Action onDone)
    {
        Active = true;
        Environment.Force(EnvironmentType.Dim);
        ScreenFade.FadeIn(1f, 0.3f);
        Dialogue.ShowEventChain(report);
        while (Dialogue.Showing) yield return null;
        ScreenFade.FadeOut(fadeOutDuration);
        yield return new WaitForSeconds(fadeOutDuration);
        Active = false;
        Busy = false;
        onDone?.Invoke();
    }

    private static IEnumerator Play(bool playIntro, System.Action onLanded, bool newGame)
    {
        bool skip = Settings.Inst.SkipTitleScreen;
        bool intro = newGame && !skip;
        Active = playIntro && !skip;

        if (intro)
        {
            Environment.Force(EnvironmentType.Dim);
            ScreenFade.FadeIn(1f, 0.3f);
            Dialogue.ShowEventChain(DiveRecord.Generate());
        }

        Gen.GenerateAllFor(World.Inst);

        if (intro)
            while (Dialogue.Showing) yield return null;

        if (!skip)
            yield return new WaitForSeconds(1f);

        Main.GUIMenu.gameObject.SetActive(false);
        World.Inst.PopulateNavMap();

        // Hide the setup behind black so the camera snap and the world spawning in
        // aren't visible for the first frames of the load.
        if (!skip)
        {
            ScreenFade.FadeOut(0.3f);
            yield return new WaitForSeconds(0.3f);
        }

        Vector3 spawnPosition = World.Inst.SpawnPoint;
        foreach (PlayerInfo player in Save.Inst.players)
        {
            if (player.Machine == null) Entity.SpawnFromInfo(player, false);
            player.position = spawnPosition;
            player.Machine.transform.position = spawnPosition;
            // Safe at the destination spawn — drop the world-switch protection so
            // the player lands and resumes control instead of hovering mid-air.
            player.EndWorldSwitchProtection();
        }
        PlayerSync.HostClaimPlayer(Save.Inst.players[0].uid);
        ViewPort.SnapTo(spawnPosition);

        // Pets follow the party into every world they enter.
        foreach (MobInfo pet in Save.Inst.pets)
        {
            if (pet.Destroyed) continue;
            pet.position = spawnPosition;
            if (pet.Machine == null) Entity.SpawnFromInfo(pet, true);
            pet.Machine.transform.position = spawnPosition;
        }

        Environment.Release();
        yield return new WaitForSeconds(3.5f);
        Dive.SpawnStowaways(Ship.PlatformCenter);
        ScreenFade.FadeIn(LandFadeDuration, LandFadeDelay);
        Active = false;
        Busy = false;
        onLanded?.Invoke();
        yield return new WaitForSeconds(LandFadeDelay);
        if (World.IsHub)
        {
            yield return new WaitForSeconds(LandFadeDuration * 0.5f);
            if (Save.Inst.current == GenType.Ship && !Save.Inst.broadcastShown)
            {
                BroadcastBell.ShowInstructions();
                Save.Inst.broadcastShown = true;
            }
            else
                BroadcastBell.ShowDestroyed();
        }
        if (Save.Inst.current == GenType.Abyss)
        {
            BarkModule.OnLanding();
            yield return ScreenShake.Decay(LandShakeSpeed, LandShakeStrength, LandShakeDuration);
        }
    }
}
