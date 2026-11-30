using UnityEngine;
using System.Threading.Tasks;

public class ParticleComponent : MonoBehaviour
{
    private const float LightningGlowIntensity = 8f;
    private const float LightningGlowRange = 30f;
    private static readonly Color LightningGlowColor = new (0.8f, 0.85f, 1f);

    private Animator _animator;
    private AnimatorStateInfo _stateInfo;
    private Light _glow;
    private Color _glowColor;
    private float _glowIntensity;
    private float _glowRange;
    private Transform _follow;
    private Vector3 _followOffset;

    void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    void Update()
    {
        // World-space particles have no anchor; anchored ones ride their entity.
        if (_follow) transform.position = _follow.position + _followOffset;
    }

    public void Spawn(Vector3 position, Transform follow, Particles id, int max)
    {
        _follow = follow;
        _followOffset = follow != null ? position - follow.position : Vector3.zero;
        transform.position = position;
        transform.rotation = ViewPort.CurrentRotation;
        if (_glow == null)
        {
            _glow = transform.Find("Sprite/Glow")?.GetComponent<Light>();
            if (_glow != null)
            {
                _glowColor = _glow.color;
                _glowIntensity = _glow.intensity;
                _glowRange = _glow.range;
                WorldLights.Register(_glow);
            }
        }
        if (_glow != null)
        {
            bool lightning = id == Particles.Lightning;
            _glow.enabled = id == Particles.Fire || lightning;
            _glow.color = lightning ? LightningGlowColor : _glowColor;
            _glow.intensity = lightning ? LightningGlowIntensity : _glowIntensity;
            _glow.range = lightning ? LightningGlowRange : _glowRange;
        }
        // There is no ParticleLightning clip, so reuse the spark as the bright flash.
        uint variation = max > 0 ? (uint)UnityEngine.Random.Range(1, max + 1) : 0u;
        string clip = id == Particles.Lightning
            ? "ParticleSpark"
            : "Particle" + id + (variation > 0 ? variation.ToString() : "");
        _animator.Play(clip, 0, 0f);
        CheckFinish();
    }

    private async void CheckFinish()
    {
        _stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        while (_stateInfo.normalizedTime < 1 || _animator.IsInTransition(0))
        {
            await Task.Delay(100); // Check every 100 milliseconds
            if (this)
            {
                _stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
            }
            else return; // Exit if the object has been destroyed
        }
        if (this)
        {
            transform.position = new Vector3(0, 500, 0);
            Particle.ReturnToPool(gameObject);
        }
    }
}
