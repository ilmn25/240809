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

    private static readonly string[] NewGameIntro =
    {
        "Ship terminal online. Winch, chain, bell: nominal.",
        "Welcome aboard, Delver. The company has a quota, and the deep will not meet it for you.",
        "The diving bell is your terminal. Pick a moon at it and land; the bell comes down with you.",
        "At the diving bell, call an extraction bell. It drops nearby — fill it with what the deep is worth.",
        "It hauls back up after a minute, or surface at the diving bell to pull it up fast. The deep takes an extraction fee.",
        "Between dives the collection bell hangs beside the platform. Load it and extract from the terminal before you land.",
        "Night belongs to them. Fall in the dark and the unbanked cargo is lost.",
        "Meet the quota before your landings run out. Miss it, and the company finds someone else.",
        "Try not to die. It's expensive.",
    };

    public static void Start(bool playIntro = false, System.Action onLanded = null)
    {
        Busy = true;
        Weather.Stop();
        new CoroutineTask(Play(playIntro, onLanded));
    }

    private static IEnumerator Play(bool playIntro, System.Action onLanded)
    {
        bool skip = Settings.Inst.SkipTitleScreen;
        Active = playIntro && !skip;

        if (playIntro && !skip)
        {
            Environment.Force(EnvironmentType.Dim);
            ScreenFade.FadeIn(1f, 0.3f);
            if (Save.Inst.id == null)
                Dialogue.ShowEventChain(NewGameIntro);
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
        yield return new WaitForSeconds(3.5f);
        ScreenFade.FadeIn(LandFadeDuration, LandFadeDelay);
        Active = false;
        Busy = false;
        onLanded?.Invoke();
        yield return new WaitForSeconds(LandFadeDelay);
        if (Save.Inst.current == GenType.Abyss)
        {
            BarkModule.OnLanding();
            yield return ScreenShake.Decay(LandShakeSpeed, LandShakeStrength, LandShakeDuration);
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
