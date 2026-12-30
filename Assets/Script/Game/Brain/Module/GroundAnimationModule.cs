using UnityEngine;

public class GroundAnimationModule : MobModule
{
    public GroundAnimationModule() { updateMode = UpdateMode.Everyone; }
    private const float BounceSpeed = 1.35f;
    private const float BounceRange = 0.125f;
    private const float TrailFrequency = 0.5f;
    private const float FlipDuration = 0.06f; 
    
    private int _flipDirection;
    private float _nextTrailTimer = 0f;
    private Vector2Int _animDirection = Vector2Int.zero;

    private int _currentScaleState;
    private float _flipTimer;
    private Vector3 _originalScale;
    private Vector3 _flatScale;
    private Vector3 _targetScale;
    private ScalePop _pop = new(PopFrom);
    private float _lastPop = 1f;

    private const float PopFrom = 0.82f;

    public void Bounce() => _pop.Restart(PopFrom);

    public override void Initialize()
    {
        _targetScale = Info.Sprite.localScale;
        _originalScale = Info.Sprite.localScale;
        _flatScale = new Vector3(0, _originalScale.y, 1); 
    }

 
    public override void Update()
    {
        if (Info is PlayerInfo && ((PlayerInfo)Info).PlayerStatus != PlayerStatus.Active) return;
        _pop.Advance(Time.deltaTime);
        if (Info.IsInRenderRange)
        {
            bool faceTarget = Info.FaceTarget;
            Vector3 targetScreenDir = Info.TargetScreenDir;

            if (faceTarget)
            {
                _animDirection = new Vector2Int((int)Mathf.Sign(targetScreenDir.x), 0);

                if (Info.Equipment != null)
                    EquipTrackTarget(targetScreenDir);
            }
            else
            { 
                SetDirectionToMovement();
            } 
            HandleBounceAndTrail();
            HandleFlipCheck();
            HandleScaling();
            ApplyPop();
        } 
    }
 
    public void EquipTrackTarget(Vector3 targetScreenDir)
    {
        float angle = Mathf.Atan2(targetScreenDir.y, targetScreenDir.x) * Mathf.Rad2Deg;

        if (angle > 90)
            angle = 180 - angle;
        else if (angle < -90)
            angle = -angle - 180;

        float z = Mathf.Lerp(-0.45f, 0.45f, (angle + 90) / 180);
        if (z is > 0f and <= 0.12f)
            z = 0.12f;
        else if (z is < 0f and >= -0.11f)
            z = -0.11f;
        // Normalize angle to 0–360
        Info.SpriteToolTrack.localPosition = new Vector3(0, 0.4f, z);
        Info.SpriteToolTrack.localRotation = Quaternion.Euler(80, 0, (angle + 360) % 360);
    }
    
    void SetDirectionToMovement()
    {
        Vector3 direction = Info.Direction;
        Vector2 rawDirection = new Vector2(direction.x, direction.z);
        rawDirection.Normalize();

        if (rawDirection != Vector2.zero)
        {
            rawDirection.x = Mathf.Abs(rawDirection.x) < 0.1f ? 0 : Mathf.Sign(rawDirection.x);
            rawDirection.y = Mathf.Abs(rawDirection.y) < 0.1f ? 0 : Mathf.Sign(rawDirection.y);
            rawDirection = ViewPort.GetRelativeDirection(rawDirection); 
            _animDirection = new Vector2Int((int)rawDirection.x, (int)rawDirection.y);
        }
    }

    private float _bounceTimer;
    void HandleBounceAndTrail()
    {
        Vector3 direction = Info.Direction;
        bool isGrounded = Info.IsGrounded;
        float speedCurrent = Info.SpeedCurrent;
        float speedTarget = Info.SpeedTarget;
        bool isMoving = direction.magnitude > 0.5f && isGrounded;

        if (isMoving)
        { 
            _bounceTimer += Time.deltaTime * BounceSpeed * Mathf.Clamp01((speedCurrent * 1.5f) / Mathf.Max(speedTarget, 0.01f));
            float newY = Mathf.PingPong(_bounceTimer, BounceRange);
            Info.Sprite.localPosition = new Vector3(Info.Sprite.localPosition.x, newY, Info.Sprite.localPosition.z);

            if (Time.time >= _nextTrailTimer)
            { 
                _nextTrailTimer = Time.time + TrailFrequency;
                if (Info == Main.PlayerInfo)
                {
                    Audio.PlaySFX((SfxID)Random.Range((int)SfxID.Footsteps1, (int)SfxID.Footsteps2 + 1), Machine.transform.position);
                    Particle.Create(Machine.transform.position, Particles.Dust, true);
                }
                else
                {
                    Particle.Create(Machine.transform.position, Particles.Dust, false);
                }
            }
        }
        else
        {
            Info.Sprite.localPosition = new Vector3(Info.Sprite.localPosition.x, 0, Info.Sprite.localPosition.z);
        }
    }

    void HandleFlipCheck()
    {
        if (_animDirection.x != 0)
        {
            if (!Mathf.Approximately(Mathf.Sign(_animDirection.x), Mathf.Sign(_targetScale.x)))
            {
                _flipDirection = _animDirection.x;
                _targetScale = new Vector3(Mathf.Sign(_flipDirection), _originalScale.y, _originalScale.z);
                _flipTimer = 0f;
                _currentScaleState = 1;
            }
        }
    }

    private void ApplyPop()
    {
        float pop = _pop.Scale;
        if (Mathf.Approximately(pop, _lastPop)) return;
        Info.Sprite.localScale *= pop / _lastPop;
        _lastPop = pop;
    }

    void HandleScaling()
    {
        if (_currentScaleState == 1)
        {
            _flipTimer += Time.deltaTime;
            Info.Sprite.localScale = Vector3.Lerp(_originalScale, _flatScale, _flipTimer / FlipDuration);

            if (_flipTimer >= FlipDuration)
            {
                Info.Sprite.localScale = _flatScale;
                _flipTimer = 0f;
                _currentScaleState = 2;
            }
        }
        else if (_currentScaleState == 2)
        {
            _flipTimer += Time.deltaTime;
            Info.Sprite.localScale = Vector3.Lerp(_flatScale, _targetScale, _flipTimer / FlipDuration);

            if (_flipTimer >= FlipDuration)
            {
                Info.Sprite.localScale = _targetScale;
                _currentScaleState = 0;
            }
        }
    }
}
