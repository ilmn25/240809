using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StructureMachine : EntityMachine, IActionPrimaryResource, ISpawnSwing
{
    private static readonly Dictionary<ID, Particles[]> ConvertParticles = new()
    {
        [ID.Campfire] = new[] { Particles.Fire, Particles.Smoke },
        [ID.Grill] = new[] { Particles.Fire, Particles.Smoke },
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
    private static readonly HashSet<ID> WindSwayPlants = new()
    {
        ID.Grass, ID.Bush, ID.Deathcap, ID.Orchids, ID.Tulips, ID.Daisies,
        ID.OysterShrooms, ID.Toadstool, ID.Cotton,
        ID.PineTree, ID.BirchTree, ID.OakTree, ID.BurnedTree,
    };

    protected SpriteRenderer SpriteRenderer;
    protected Light PointLight;
    protected SpriteRenderer AttachmentRenderer;
    protected Vector3 _spritePosition;
    private Vector3 _spriteScale;
    private Vector3 _attachmentPosition;
    private float _spritePivotY;
    private float _pointLightIntensity;
    private int _particleCursor;
    private bool _powered;
    private const float HitSwayTime = 0.3f;
    private const float HitSwayAngle = 5f;
    private const float HitSwaySpeed = 34f;
    private const float PlacePopFrom = 0.6f;
    private const float InteractPopFrom = 0.82f;
    private float _swayTime = HitSwayTime;
    private float _swayDuration = HitSwayTime;
    private float _swayAmplitude = HitSwayAngle;
    private float _swaySpeed = HitSwaySpeed;
    private bool _swayApplied;
    private Vector3 _lastSpriteOffset;
    private ScalePop _pop = new(PlacePopFrom);

    protected virtual Color PointLightColor => new Color(0.64f, 0.63f, 0.57f);
    protected virtual float PointLightRange => 15.75f;
    protected virtual Color SpotLightColor => PointLightColor;
    protected virtual Vector3 SpriteOffset => Vector3.zero;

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
        _spriteScale = SpriteRenderer.transform.localScale;
        _spritePivotY = SpriteRenderer.sprite != null ? SpriteRenderer.sprite.bounds.min.y : 0f;
        AttachmentRenderer = transform.Find("Sprite/Attachment")?.GetComponent<SpriteRenderer>();
        if (AttachmentRenderer != null)
            _attachmentPosition = AttachmentRenderer.transform.localPosition;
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
        _swayTime = _swayDuration = HitSwayTime;
        _swayAmplitude = HitSwayAngle;
        _swaySpeed = HitSwaySpeed;
        _pop.Cancel();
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
        UpdateSway();
    }

    public void ShakeOnHit() => Sway(HitSwayAngle, HitSwayTime, HitSwaySpeed);

    public void SwingIntoPlace() => Swing(PlacePopFrom);

    public void SwingFromInteraction() => Swing(InteractPopFrom);

    public void InteractFeedback()
    {
        SwingFromInteraction();
        Particle.Create(transform.position + Vector3.up * 0.5f, Particles.Smoke, false);
    }

    public static void InteractFeedback(Info info)
    {
        if (info?.Machine is StructureMachine structure) structure.InteractFeedback();
    }

    private void Swing(float popFrom) => Bounce(popFrom, HitSwayTime, HitSwayAngle, HitSwayTime, HitSwaySpeed);

    public void Bounce(float popFrom, float popDuration, float amplitude, float duration, float speed)
    {
        Sway(amplitude, duration, speed);
        _pop.Restart(popFrom, popDuration);
    }

    public void Sway(float amplitude, float duration, float speed)
    {
        _swayTime = 0f;
        _swayDuration = Mathf.Max(0.01f, duration);
        _swayAmplitude = amplitude;
        _swaySpeed = speed;
    }

    private bool Sways => WindSwayPlants.Contains(Info.id);

    private void UpdateSway()
    {
        if (_swayTime < _swayDuration)
            _swayTime = Mathf.Min(_swayDuration, _swayTime + Time.deltaTime);
        _pop.Advance(Time.deltaTime);
        Vector3 offset = SpriteOffset;
        if (_swayTime >= _swayDuration && !_pop.Active && !Sways && !_swayApplied && offset == Vector3.zero && _lastSpriteOffset == Vector3.zero) return;
        _lastSpriteOffset = offset;
        ApplySpriteTransform(_spritePosition);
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
        if (SpriteRenderer == null) return;
        SpriteRenderer.transform.localPosition = _spritePosition;
        SpriteRenderer.transform.localScale = _spriteScale;
        SpriteRenderer.transform.rotation = ViewPort.CurrentRotation;
        _swayApplied = false;
        _lastSpriteOffset = Vector3.zero;
    }

    protected void UpdateConvertVisuals(bool converting, bool glow)
    {
        if (SpriteRenderer != null)
            ApplySpriteTransform(converting ? WorkOffset() : _spritePosition);
        if (!glow || PointLight == null) return;

        SetPointLight(converting);
        if (converting) PulsePointLight();
        else ResetPointLight();
    }

    private Vector3 WorkOffset() => _spritePosition + WorkJitter(1f);

    private void ApplySpriteTransform(Vector3 position)
    {
        position += SpriteOffset;
        Transform sprite = SpriteRenderer.transform;
        Quaternion orbit = ViewPort.CurrentRotation;
        float angle = Sways ? Wind.SwayAt(transform.position) : 0f;
        if (_swayTime < _swayDuration)
            angle += _swayAmplitude * Mathf.Sin(_swaySpeed * _swayTime) * (1f - _swayTime / _swayDuration);

        float pop = _pop.Scale;
        sprite.localScale = _spriteScale * pop;

        if (Mathf.Abs(angle) < 0.001f && Mathf.Abs(pop - 1f) < 0.001f)
        {
            sprite.localPosition = position;
            if (!_swayApplied) return;
            sprite.rotation = orbit;
            _swayApplied = false;
            return;
        }

        Quaternion rotation = Quaternion.Euler(0f, 0f, angle) * orbit;
        Vector3 pivot = new Vector3(0f, _spritePivotY, 0f);
        Vector3 anchor = sprite.parent.TransformPoint(position) + orbit * pivot;
        sprite.rotation = rotation;
        sprite.position = anchor - rotation * pivot;
        _swayApplied = true;
    }

    private static Vector3 WorkJitter(float amplitude)
    {
        float t = Time.time * 20f;
        return new Vector3(Mathf.Sin(t) * 0.03f, Mathf.Abs(Mathf.Sin(t * 0.5f)) * 0.05f, 0f) * amplitude;
    }

    protected void SetAttachment(Sprite sprite, bool shown = true, Vector3? position = null)
    {
        if (AttachmentRenderer == null) return;
        AttachmentRenderer.sprite = sprite;
        AttachmentRenderer.transform.localPosition = position ?? _attachmentPosition;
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