using UnityEngine;

public abstract class BellMachine : StructureMachine
{
    protected static readonly Vector3 ChainOffset = new Vector3(0f, 1.6f, 0f);
    private const float ChainShuffleTime = 3.5f;
    private const float ChainShuffleAmplitude = 0.3f;
    private const float ChainShuffleSpeed = 22f;
    private const float ChainShootTime = 1.1f;
    private const float ChainShootDistance = 30f;
    private const float ShakeAmplitude = 9f;
    private const float ShakeTime = 0.8f;
    private const float ShakeSpeed = 40f;

    private Vector3 _chainLocalPosition = ChainOffset;
    private float _chainShuffleTime;
    private float _chainShootTime;

    public override void OnStart()
    {
        base.OnStart();
        SetAttachment(Cache.LoadSprite("Sprite/Chain"), true, ChainOffset);
        _chainLocalPosition = ChainOffset;
        _chainShuffleTime = 0f;
        _chainShootTime = 0f;
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        UpdateChainShuffle();
        UpdateChainShoot();
        AlignChainToOrbit();
    }

    public void StartChainShuffle() => _chainShuffleTime = ChainShuffleTime;

    public void StartChainShootUp()
    {
        _chainShuffleTime = 0f;
        _chainShootTime = ChainShootTime;
    }

    public void Shake()
    {
        StartChainShuffle();
        Sway(ShakeAmplitude, ShakeTime, ShakeSpeed);
    }

    private void UpdateChainShuffle()
    {
        if (_chainShuffleTime <= 0f) return;
        _chainShuffleTime -= Time.deltaTime;
        if (_chainShuffleTime <= 0f)
        {
            _chainLocalPosition = ChainOffset;
            return;
        }
        float decay = _chainShuffleTime / ChainShuffleTime;
        float y = ChainOffset.y - Mathf.Abs(Mathf.Sin(_chainShuffleTime * ChainShuffleSpeed)) * ChainShuffleAmplitude * decay;
        _chainLocalPosition = new Vector3(ChainOffset.x, y, ChainOffset.z);
    }

    private void UpdateChainShoot()
    {
        if (_chainShootTime <= 0f) return;
        _chainShootTime -= Time.deltaTime;
        float t = 1f - Mathf.Clamp01(_chainShootTime / ChainShootTime);
        _chainLocalPosition = ChainOffset + Vector3.up * (ChainShootDistance * t * t * t);
    }

    private void AlignChainToOrbit()
    {
        if (AttachmentRenderer == null || !AttachmentRenderer.gameObject.activeSelf) return;
        Transform sprite = SpriteRenderer.transform;
        Quaternion orbit = ViewPort.CurrentRotation;
        Vector3 anchor = sprite.parent.TransformPoint(_spritePosition + SpriteOffset) + orbit * Vector3.Scale(sprite.localScale, _chainLocalPosition);
        AttachmentRenderer.transform.SetPositionAndRotation(anchor, orbit);
    }
}
