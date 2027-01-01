using System.Text;
using UnityEngine;

public partial class GUIMenu
{
    private static readonly MenuScreen[] SettingsScreens = { MenuScreen.Display, MenuScreen.Audio, MenuScreen.Gameplay, MenuScreen.Keybinds };
    private static readonly string[] DisplayRows = { "Fullscreen", "Resolution", "Render Scale", "Max FPS" };
    private static readonly string[] AudioRows = { "BGM Volume", "Ambience Volume", "SFX Volume" };
    private static readonly string[] GameplayRows = { "Text Speed", "Tutorial", "Autosave", "Skip Title Screen", "Hotbar Scroll" };

    private static string RenderSettings()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < SettingsScreens.Length; i++)
            sb.Append(i > 0 ? "\n" : "").Append(Row(i + 1, SettingsScreens[i].ToString()));
        return sb.ToString();
    }

    private void PingSetting(int index)
    {
        MenuScreen screen = SettingsScreens[index];
        Ping(screen.ToString().ToLowerInvariant(), () => TransitionTo(screen), post: false);
    }

    private string RenderDisplay()
    {
        Settings s = Settings.Inst;
        Vector2Int res = s.Fullscreen ? Settings.NativeResolution : Settings.Resolutions[s.ResolutionIndex];
        return Rows(DisplayRows, new[]
        {
            s.Fullscreen ? "On" : "Off",
            $"{res.x}x{res.y}",
            Settings.RenderScaleLabels[s.RenderScaleIndex],
            Settings.FpsLimits[s.FpsIndex].ToString(),
        });
    }

    private string RenderAudio()
    {
        Settings s = Settings.Inst;
        return Rows(AudioRows, new[]
        {
            Mathf.RoundToInt(s.BgmVolume * 100).ToString(),
            Mathf.RoundToInt(s.AmbienceVolume * 100).ToString(),
            Mathf.RoundToInt(s.SfxVolume * 100).ToString(),
        });
    }

    private string RenderGameplay()
    {
        Settings s = Settings.Inst;
        return Rows(GameplayRows, new[]
        {
            (Settings.ScrollSpeeds[s.ScrollSpeedIndex] * 100) + "%",
            s.TutorialEnabled ? "On" : "Off",
            Settings.AutoSaveLabels[s.AutoSaveIndex],
            s.SkipTitleScreen ? "On" : "Off",
            Settings.HotbarScrollLabels[s.HotbarScrollIndex],
        });
    }

    private void CycleDisplay(int index)
    {
        Settings s = Settings.Inst;
        switch (index)
        {
            case 0:
                s.Fullscreen = !s.Fullscreen;
                break;
            case 1:
                s.ResolutionIndex = (s.ResolutionIndex + 1) % Settings.Resolutions.Length;
                break;
            case 2:
                s.RenderScaleIndex = (s.RenderScaleIndex + 1) % Settings.RenderScales.Length;
                break;
            case 3:
                s.FpsIndex = (s.FpsIndex + 1) % Settings.FpsLimits.Length;
                break;
        }
        ApplySettings();
    }

    private void CycleAudio(int index)
    {
        Settings s = Settings.Inst;
        switch (index)
        {
            case 0:
                s.BgmVolume = CycleVolume(s.BgmVolume);
                break;
            case 1:
                s.AmbienceVolume = CycleVolume(s.AmbienceVolume);
                break;
            case 2:
                s.SfxVolume = CycleVolume(s.SfxVolume);
                break;
        }
        ApplySettings();
    }

    private void CycleGameplay(int index)
    {
        Settings s = Settings.Inst;
        switch (index)
        {
            case 0:
                s.ScrollSpeedIndex = (s.ScrollSpeedIndex + 1) % Settings.ScrollSpeeds.Length;
                break;
            case 1:
                s.TutorialEnabled = !s.TutorialEnabled;
                break;
            case 2:
                s.AutoSaveIndex = (s.AutoSaveIndex + 1) % Settings.AutoSaveLabels.Length;
                break;
            case 3:
                s.SkipTitleScreen = !s.SkipTitleScreen;
                break;
            case 4:
                s.HotbarScrollIndex = (s.HotbarScrollIndex + 1) % Settings.HotbarScrollLabels.Length;
                break;
        }
        ApplySettings();
    }

    private void ApplySettings()
    {
        Settings.Apply();
        Settings.Save();
        RenderNoScroll();
    }

    private static float CycleVolume(float v)
    {
        int percent = Mathf.RoundToInt(v * 100);
        percent = (percent + 10) % 110; // 0,10,...,100 -> 0
        return Mathf.Clamp(percent, 0, 100) / 100f;
    }
}
