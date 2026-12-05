using System.Collections.Generic;
using UnityEngine;

public class Audio
{
    private const int SfxPoolSize = 12;
    private const int AmbiencePoolSize = 4;
    private const float SfxFullVolumeDistance = 4f;
    private const float SfxSilentDistance = 16f;
    private const float SfxPitchJitter = 0.06f;

    private static readonly Dictionary<SfxID, float> BaseVolumes = new Dictionary<SfxID, float>
    {
        { SfxID.HitMetal, 0.3f },
        { SfxID.HitStone, 4f },
        { SfxID.Footsteps1, 0.4f },
        { SfxID.Footsteps2, 0.4f },
        { SfxID.Text, 0.3f },
        { SfxID.Sword, 0.2f },
        { SfxID.Wind, 0.7f },
    };

    private static readonly List<Voice> Sfx = new List<Voice>();
    private static readonly List<Voice> Ambience = new List<Voice>();
    private static Voice _bgm;

    private class Voice
    {
        public AudioSource Source;
        public float Base = 1f;
        public Vector3? Position;

        public void ApplyVolume(float setting)
        {
            Source.volume = Base * setting * Falloff(Position);
        }
    }

    public static void Initialize()
    {
        GameObject audioManager = new GameObject("Audio");
        _bgm = CreateVoice(audioManager);

        for (int i = 0; i < AmbiencePoolSize; i++)
        {
            Ambience.Add(CreateVoice(audioManager));
        }

        for (int i = 0; i < SfxPoolSize; i++)
        {
            Sfx.Add(CreateVoice(audioManager));
        }

        PlayBGM("FairyFountain", 0.2f);
        PlayAmbience(SfxID.Wind);
        PlayAmbience(SfxID.Noise);
    }

    public static void PlayBGM(string id, float volume = 1f, bool loop = true)
    {
        AudioClip clip = Cache.LoadAudioClip($"BGM/{id}");
        if (clip == null) return;

        _bgm.Base = volume;
        _bgm.Source.clip = clip;
        _bgm.Source.loop = loop;
        _bgm.ApplyVolume(Settings.Inst.BgmVolume);
        _bgm.Source.Play();
    }

    public static void PlayAmbience(SfxID id, bool loop = true)
    {
        AudioClip clip = Cache.LoadAudioClip($"SFX/{id}");
        if (!clip) return;

        Voice voice = FindIdle(Ambience);
        if (voice == null) return;

        voice.Base = BaseVolume(id);
        voice.Source.clip = clip;
        voice.Source.loop = loop;
        voice.ApplyVolume(Settings.Inst.AmbienceVolume);
        voice.Source.Play();
    }

    public static AudioSource PlaySFX(SfxID id, bool loop = false)
    {
        return PlaySfx(id, loop, null);
    }

    public static AudioSource PlaySFX(SfxID id, Vector3 position, bool loop = false)
    {
        return PlaySfx(id, loop, position);
    }

    public static void StopSFX(AudioSource audioSource)
    {
        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.loop = false;

        Voice voice = Sfx.Find(v => v.Source == audioSource);
        if (voice == null) return;
        voice.Base = 1f;
        voice.Position = null;
    }

    public static void Update()
    {
        foreach (Voice voice in Sfx)
        {
            if (!voice.Source.isPlaying) continue;

            if (Falloff(voice.Position) <= 0f)
            {
                voice.Source.Stop();
                voice.Position = null;
                continue;
            }

            voice.ApplyVolume(Settings.Inst.SfxVolume);
        }
    }

    public static void ApplyVolumeSettings()
    {
        if (_bgm == null) return;

        _bgm.ApplyVolume(Settings.Inst.BgmVolume);

        foreach (Voice voice in Ambience)
        {
            voice.ApplyVolume(Settings.Inst.AmbienceVolume);
        }

        foreach (Voice voice in Sfx)
        {
            if (voice.Source.isPlaying) voice.ApplyVolume(Settings.Inst.SfxVolume);
        }
    }

    private static AudioSource PlaySfx(SfxID id, bool loop, Vector3? position)
    {
        AudioClip clip = Cache.LoadAudioClip($"SFX/{id}");
        if (!clip || Falloff(position) <= 0f) return null;

        Voice voice = FindIdle(Sfx);
        if (voice == null) return null;

        voice.Base = BaseVolume(id);
        voice.Position = position;
        voice.Source.clip = clip;
        voice.Source.loop = loop;
        voice.Source.pitch = 1f + Random.Range(-SfxPitchJitter, SfxPitchJitter);
        voice.ApplyVolume(Settings.Inst.SfxVolume);
        voice.Source.Play();
        return voice.Source;
    }

    private static float Falloff(Vector3? position)
    {
        if (position == null || !Main.Player) return 1f;

        Vector3 delta = position.Value - Main.Player.transform.position;
        float t = Mathf.Clamp01((SfxSilentDistance - new Vector2(delta.x, delta.z).magnitude) /
            (SfxSilentDistance - SfxFullVolumeDistance));
        return t * t;
    }

    private static Voice FindIdle(List<Voice> pool)
    {
        foreach (Voice voice in pool)
        {
            if (!voice.Source.isPlaying) return voice;
        }
        return null;
    }

    private static Voice CreateVoice(GameObject owner)
    {
        return new Voice { Source = owner.AddComponent<AudioSource>() };
    }

    private static float BaseVolume(SfxID id)
    {
        return BaseVolumes.TryGetValue(id, out float volume) ? volume : 1f;
    }
}
