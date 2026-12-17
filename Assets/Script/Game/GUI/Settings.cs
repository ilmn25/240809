using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable]
public class Settings
{
    public static Settings Inst;
    public bool Fullscreen = true;
    public int ResolutionIndex = 0;
    public float BgmVolume = 1f;
    public float AmbienceVolume = 1f;
    public float SfxVolume = 0.5f;
    public int ScrollSpeedIndex = 1;
    public bool TutorialEnabled = true;
    public int FpsIndex = 2;
    public int AutoSaveIndex = 1; // 0 = off, 1 = on quit (default), 2 = every day
    public bool SkipTitleScreen = false;
    public int HotbarScrollIndex = 2;
    public bool HotbarScrollInitialized = true;
    public int RenderScaleIndex = 1;

    [OnDeserialized]
    private void Migrate(StreamingContext context)
    {
        if (!HotbarScrollInitialized)
        {
            HotbarScrollIndex = 2;
            HotbarScrollInitialized = true;
        }
    }
    public string LastJoinAddress = "";

    public static readonly string[] AutoSaveLabels = { "Off", "On Quit", "Every Day" };
    public static readonly string[] HotbarScrollLabels = { "Tools", "Items", "All Slots" };
    public static readonly float[] ScrollSpeeds = { 0.5f, 1f, 2f, 4f };
    public static readonly float[] RenderScales = { 0.6f, 1f, 2f };
    public static readonly string[] RenderScaleLabels = { "Pixelated", "Normal", "High" };
    public static readonly int[] FpsLimits = { 30, 60, 100, 144, 240 };

    public static readonly Vector2Int NativeResolution = new (Display.main.systemWidth, Display.main.systemHeight);

    public static readonly Vector2Int[] Resolutions = BuildResolutions();

    private static Vector2Int[] BuildResolutions()
    {
        List<Vector2Int> resolutions = new () { NativeResolution };
        foreach (Vector2Int res in new[]
                 {
                     new Vector2Int(1920, 1080),
                     new Vector2Int(1600, 900),
                     new Vector2Int(1280, 720),
                     new Vector2Int(960, 540),
                 })
            if (res.x < NativeResolution.x && res.y < NativeResolution.y && !resolutions.Contains(res))
                resolutions.Add(res);
        return resolutions.ToArray();
    }

    public static void Initialize()
    {
        Inst = Helper.FileLoad<Settings>("Settings") ?? new Settings();
        Apply();
    }

    public static void Apply()
    {
        Vector2Int res = Inst.Fullscreen
            ? NativeResolution
            : Resolutions[Mathf.Clamp(Inst.ResolutionIndex, 0, Resolutions.Length - 1)];
        Screen.SetResolution(res.x, res.y, Inst.Fullscreen);
        Application.targetFrameRate = FpsLimits[Mathf.Clamp(Inst.FpsIndex, 0, FpsLimits.Length - 1)];
        int renderScaleIndex = Mathf.Clamp(Inst.RenderScaleIndex, 0, RenderScales.Length - 1);
        UniversalRenderPipelineAsset urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        urp.renderScale = RenderScales[renderScaleIndex];
        urp.upscalingFilter = renderScaleIndex == 0 ? UpscalingFilterSelection.Point : UpscalingFilterSelection.Linear;
        Audio.ApplyVolumeSettings();
    }

    public static void Save()
    {
        Helper.FileSave(Inst, "Settings");
    }
}
