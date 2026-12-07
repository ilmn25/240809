using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StructureMachine : EntityMachine, IActionPrimaryResource
{
    private static readonly Dictionary<ID, Particles[]> ConvertParticles = new()
    {
        [ID.Campfire] = new[] { Particles.Fire, Particles.Smoke },
        [ID.Furnace] = new[] { Particles.Fire },
        [ID.Smelter] = new[] { Particles.Fire },
        [ID.Refinery] = new[] { Particles.Fire, Particles.Smoke },
        [ID.CrockPot] = new[] { Particles.Smoke },
        [ID.Pulverizer] = new[] { Particles.Dust },
        [ID.Sawmill] = new[] { Particles.Dust },
        [ID.Stonecutter] = new[] { Particles.Dust },
        [ID.Loom] = new[] { Particles.Dust },
        [ID.FieldStation] = new[] { Particles.Dust },
        [ID.Anvil] = new[] { Particles.Spark },
        [ID.Workbench] = new[] { Particles.Spark },
        [ID.Desk] = new[] { Particles.Spark },
        [ID.CarpenterWorkbench] = new[] { Particles.Spark },
        [ID.MasonryWorkbench] = new[] { Particles.Spark },
    };
    private static readonly Particles[] DefaultConvertParticles = { Particles.Smoke };

    protected SpriteRenderer SpriteRenderer;
    protected Light PointLight;
    protected SpriteRenderer AttachmentRenderer;
    private Vector3 _spritePosition;
    private float _pointLightIntensity;
    private int _particleCursor;
    private bool _powered;

    protected virtual Color PointLightColor => new Color(0.64f, 0.63f, 0.57f);
    protected virtual float PointLightRange => 6.5f;
    protected virtual Color SpotLightColor => PointLightColor;

    public bool Powered => _powered;

    public void SetPowered(bool powered)
    {
        if (_powered == powered) return;
        _powered = powered;
        OnPoweredChanged(powered);
    }

    public virtual void OnPoweredChanged(bool powered) { }

    /// <summary>Projectiles need a source MobInfo; structures aren't mobs, so
    /// they emit them with this neutral stand-in attributed to the given hitbox.</summary>
    protected static MobInfo CreateProjectileSource(HitboxType targetHitbox) =>
        new MobInfo { HitboxType = HitboxType.Enemy, targetHitboxType = targetHitbox };

    public override void OnSetup()
    {
        SpriteRenderer = transform.Find("Sprite").GetComponent<SpriteRenderer>();
        SpriteRenderer.sprite = Cache.LoadSprite("Sprite/" + Info.id);
        PointLight = transform.Find("Sprite/Glow")?.GetComponent<Light>();
        if (PointLight != null)
            _pointLightIntensity = PointLight.intensity;
        _spritePosition = SpriteRenderer.transform.localPosition;
        AttachmentRenderer = transform.Find("Sprite/Attachment")?.GetComponent<SpriteRenderer>();
        SetPointLight(false);
    }

    public override void OnStart()
    { 
        AddModule(new SpriteOrbitModule()); 
        AddModule(new StructureSpriteCullModule());   
        // Pooled GameObjects are reused: reset glow/attachment left by the previous occupant.
        SetPointLight(false);
        SetAttachment(null, false);
        ResetPointLight();
        ResetSpritePosition();
        if (PointLight != null)
        {
            PointLight.color = PointLightColor;
            PointLight.range = PointLightRange;
            PointLights.Register(PointLight, SpotLightColor);
        }
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Info is not StructureInfo info) return;
        SetPointLight(info.GlowOn);
    }

    public void SetPointLight(bool on)
    {
        if (PointLight != null && PointLight.enabled != on)
            PointLight.enabled = on;
    }

    protected void PulsePointLight()
    {
        if (PointLight != null)
            PointLight.intensity = _pointLightIntensity * (0.8f + 0.2f * Mathf.Sin(Time.time * 8f));
    }

    protected void ResetPointLight()
    {
        if (PointLight != null)
            PointLight.intensity = _pointLightIntensity;
    }

    private void ResetSpritePosition()
    {
        if (SpriteRenderer != null)
            SpriteRenderer.transform.localPosition = _spritePosition;
    }

    protected void UpdateConvertVisuals(bool converting, bool glow)
    {
        if (SpriteRenderer != null)
            SpriteRenderer.transform.localPosition = converting ? WorkOffset() : _spritePosition;
        if (!glow || PointLight == null) return;

        SetPointLight(converting);
        if (converting) PulsePointLight();
        else ResetPointLight();
    }

    private Vector3 WorkOffset()
    {
        float t = Time.time * 20f;
        return _spritePosition + new Vector3(Mathf.Sin(t) * 0.03f, Mathf.Abs(Mathf.Sin(t * 0.5f)) * 0.05f, 0f);
    }

    protected void SetAttachment(Sprite sprite, bool shown = true)
    {
        if (AttachmentRenderer == null) return;
        AttachmentRenderer.sprite = sprite;
        AttachmentRenderer.gameObject.SetActive(shown);
    }

    protected void StartEmitConvertParticles(Func<bool> isConverting)
    {
        IEnumerator Enumerator()
        {
            while (gameObject.activeSelf)
            {
                if (isConverting() && Helper.IsHost())
                    EmitConvertParticle();
                yield return new WaitForSeconds(1);
            }
        }
        StartCoroutine(Enumerator());
    }

    private void EmitConvertParticle()
    {
        Particles[] particles = ConvertParticles.TryGetValue(LootID, out Particles[] themed) ? themed : DefaultConvertParticles;
        Particle.Create(transform.position, particles[_particleCursor++ % particles.Length], false);
    }

    private ID LootID => Info.id != ID.Null ? Info.id : Info is StructureInfo structure ? structure.Loot : ID.Null;
} 