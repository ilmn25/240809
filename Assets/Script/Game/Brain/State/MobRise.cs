using UnityEngine;

class MobRise : MobState
{
    private const float DefaultRiseSpeed = 3.5f;
    private const float ParticleInterval = 0.15f;
    private const float TelegraphTime = 1.5f;

    private readonly float _depth;
    private readonly float _riseSpeed;
    private float _surfaceY;
    private float _particleTimer;
    private float _telegraph;
    private float _gravity;
    private bool _surfaced;

    public MobRise(float depth, float riseSpeed = DefaultRiseSpeed)
    {
        _depth = depth;
        _riseSpeed = riseSpeed;
    }

    public override void OnEnterState()
    {
        Info.Direction = Vector3.zero;
        Info.Burrowing = true;
        Info.PathingStatus = PathingStatus.Reached;
        _gravity = Info.Gravity;
        Info.Gravity = 0f;
        _telegraph = TelegraphTime;
        _surfaced = false;
        _surfaceY = Machine.transform.position.y;
        Vector3 position = Machine.transform.position;
        position.y -= _depth;
        Machine.transform.position = position;
        Info.position = position;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = false;
        Particle.Create(new Vector3(position.x, _surfaceY + 0.1f, position.z), Particles.Dust, true);
    }

    public override void OnUpdateState()
    {
        if (!Helper.IsHost()) return;

        _particleTimer += Time.deltaTime;
        if (_particleTimer >= ParticleInterval)
        {
            _particleTimer = 0f;
            Particle.Create(new Vector3(Info.position.x, _surfaceY + 0.1f, Info.position.z), Particles.HitDust, false);
        }

        if (_telegraph > 0f)
        {
            _telegraph -= Time.deltaTime;
            if (_telegraph > 0f) return;
            if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = true;
        }

        Vector3 position = Machine.transform.position;
        position.y = Mathf.MoveTowards(position.y, _surfaceY, _riseSpeed * Time.deltaTime);
        Machine.transform.position = position;
        Info.position = position;

        if (position.y >= _surfaceY)
        {
            _surfaced = true;
            Machine.SetState<DefaultState>();
        }
    }

    public override void OnExitState()
    {
        if (!_surfaced)
        {
            Info.Velocity = Vector3.zero;
            Vector3 position = Machine.transform.position;
            position.y = _surfaceY;
            Machine.transform.position = position;
            Info.position = position;
        }
        Info.Burrowing = false;
        Info.Gravity = _gravity;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = true;
    }
}
