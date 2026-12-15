using UnityEngine;
using System.Threading.Tasks;

public class ParticleComponent : MonoBehaviour
{
    private const float WindDriftSmoke = 2.5f;
    private const float WindDriftDust = 3.5f;
    private const float LightningGlowIntensity = 8f;
    private const float LightningGlowRange = 45f;
    private static readonly Color LightningGlowColor = new (0.8f, 0.85f, 1f);

    private Animator _animator;
    private AnimatorStateInfo _stateInfo;
    private Light _pointLight;
    private Color _pointLightColor;
    private float _pointLightIntensity;
    private float _pointLightRange;
    private Transform _follow;
    private Vector3 _followOffset;
    private float _windDrift;

    void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    void Update()
    {
        // World-space particles have no anchor; anchored ones ride their entity.
        if (_follow) transform.position = _follow.position + _followOffset;
        if (_windDrift > 0f && Wind.Active)
            transform.position += Wind.Direction * (Wind.Gust * _windDrift * Time.deltaTime);
    }

    public void Spawn(Vector3 position, Transform follow, Particles id, int max)
    {
        _follow = follow;
        _followOffset = follow != null ? position - follow.position : Vector3.zero;
        _windDrift = id == Particles.Smoke ? WindDriftSmoke
            : id is Particles.Dust or Particles.HitDust ? WindDriftDust : 0f;
        transform.position = position;
        transform.rotation = ViewPort.CurrentRotation;
        if (_pointLight == null)
        {
            _pointLight = transform.Find("Sprite/Glow")?.GetComponent<Light>();
            if (_pointLight != null)
            {
                _pointLightColor = _pointLight.color;
                _pointLightIntensity = _pointLight.intensity;
                _pointLightRange = _pointLight.range;
            }
        }
        if (_pointLight != null)
        {
            bool lightning = id == Particles.Lightning;
            _pointLight.enabled = id == Particles.Fire || lightning;
            _pointLight.color = lightning ? LightningGlowColor : _pointLightColor;
            _pointLight.intensity = lightning ? LightningGlowIntensity : _pointLightIntensity;
            _pointLight.range = lightning ? LightningGlowRange : _pointLightRange;
            PointLights.Register(_pointLight, _pointLight.color);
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
