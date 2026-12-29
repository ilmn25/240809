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

    private const float LandFadeDuration = 2f;
    private const float LandFadeDelay = 0.5f;
    private const float LandShakeSpeed = 160f;
    private const float LandShakeStrength = 1.1f;

    private static readonly string[] NewGameIntro =
    {
        "They are coming...",
    };

    public static void Start(bool playIntro = false)
    {
        Busy = true;
        Weather.Stop();
        new CoroutineTask(Play(playIntro));
    }

    private static IEnumerator Play(bool playIntro)
    {
        bool skip = Settings.Inst.SkipTitleScreen;
        Active = playIntro && !skip;

        if (playIntro && !skip)
        {
            Environment.Force(EnvironmentType.Dim);
            ScreenFade.FadeIn(1f, 0.3f);
            Dialogue.ShowEventChain(Save.Inst.id == null ? NewGameIntro : new[] { "The horror continues..." });
        }

        GenerateWorlds();

        if (playIntro && !skip)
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
        if (skip)
        {
            yield return new WaitForSeconds(3f);
            ScreenFade.FadeIn(0.5f);
            Active = false;
            Busy = false;
            yield break;
        }
        yield return new WaitForSeconds(2.1f);
        ScreenFade.FadeIn(LandFadeDuration, LandFadeDelay);
        Active = false;
        Busy = false;
        if (playIntro) yield break;
        yield return new WaitForSeconds(LandFadeDelay);
        yield return LandShake(LandFadeDuration);
    }

    private static IEnumerator LandShake(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            ScreenShake.Shake(
                Mathf.Lerp(LandShakeSpeed, LandShakeSpeed * 0.4f, t),
                Mathf.Lerp(LandShakeStrength, 0f, t * t),
                0.12f);
            yield return null;
        }
    }

    private static void GenerateWorlds()
    {
        foreach (var kv in Save.Inst.worlds)
        {
            Gen.GenerateAllFor(kv.Value);
        }
    }
}
