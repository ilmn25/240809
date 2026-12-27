using System.Collections;
using UnityEngine;

public class GiantWormSegmentMachine : MobMachine
{
    private const float ShakeDuration = 0.2f;
    private const float ShakeStrength = 0.25f;
    private static readonly Color HitFlash = new Color(1f, 0.55f, 0.4f);

    private WormBodyModule _owner;
    private Collider _collider;
    private Coroutine _hitReaction;

    public static new Info CreateInfo()
    {
        return new GiantWormSegmentInfo
        {
            HealthMax = GiantWormMachine.BodyPartHealth,
            KnockBackResistance = 0f,
            CharSprite = ID.GiantWorm,
            DeathSfx = SfxID.Thunder,
        };
    }

    public override void OnStart()
    {
        AddModule(new SpriteOrbitModule());
        _collider = GetComponent<Collider>();
        StopHitReaction();
    }

    public void SetOwner(WormBodyModule owner) => _owner = owner;

    public bool OwnedBy(WormBodyModule owner) => _owner == owner;

    public void SetVisible(bool visible)
    {
        Info.SpriteCharRenderer.enabled = visible;
        if (_collider != null) _collider.enabled = visible;
    }

    public void OnDamaged()
    {
        if (!gameObject.activeInHierarchy) return;
        StopHitReaction();
        _hitReaction = StartCoroutine(HitReaction());
        Particle.Create(transform.position + Vector3.up * 0.5f, Particles.BloodBlack, true);
    }

    public void Die()
    {
        WormBodyModule owner = _owner;
        _owner = null;
        StopHitReaction();
        Info.Destroy();
        owner?.OnSegmentKilled(this);
    }

    private IEnumerator HitReaction()
    {
        Transform sprite = Info.SpriteChar;
        SpriteRenderer renderer = Info.SpriteCharRenderer;
        float elapsed = 0f;
        while (elapsed < ShakeDuration)
        {
            elapsed += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01(elapsed / ShakeDuration);
            Vector3 jitter = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            sprite.localPosition = jitter * (ShakeStrength * fade);
            renderer.color = Color.Lerp(Color.white, HitFlash, fade);
            yield return null;
        }
        sprite.localPosition = Vector3.zero;
        renderer.color = Color.white;
        _hitReaction = null;
    }

    private void StopHitReaction()
    {
        if (_hitReaction != null) StopCoroutine(_hitReaction);
        _hitReaction = null;
        if (Info.SpriteChar != null) Info.SpriteChar.localPosition = Vector3.zero;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.color = Color.white;
    }
}

[System.Serializable]
public class GiantWormSegmentInfo : EnemyInfo
{
    protected override void OnUpdate()
    {
        if (!Helper.IsHost() || Destroyed || Health > 0) return;
        ((GiantWormSegmentMachine)Machine).Die();
    }

    protected override void OnHit(Projectile projectile)
    {
        base.OnHit(projectile);
        if (Machine is GiantWormSegmentMachine segment) segment.OnDamaged();
    }
}
