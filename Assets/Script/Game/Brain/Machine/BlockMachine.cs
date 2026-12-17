using UnityEngine;

public class BlockMachine : EntityMachine, IActionPrimaryResource, IActionSecondaryInteract, ISpawnSwing
{
    private const float MiningBoxScale = 1.04f;
    private const float PulseIdleSpeed = 2.5f;
    private const float PulseWorkingSpeed = 7f;
    private const float PulseIdleAmplitude = 0.015f;
    private const float PulseWorkingAmplitude = 0.04f;
    private const float PopFrom = 0.55f;
    private const float HitPulseDuration = 0.18f;
    private const float HitPulseAmount = 0.06f;

    public new BlockInfo Info => GetModule<BlockInfo>();
    public static Info CreateInfo() => new BlockInfo();

    private bool _miningBox;
    private float _baseScale = 1f;
    private ScalePop _pop = new(PopFrom);
    private float _hitTime = HitPulseDuration;
    private float _lastHealth;

    public override void OnSetup()
    {
        _miningBox = Info.id == ID.MiningBox;
        _baseScale = _miningBox ? MiningBoxScale : 1f;
        BlockPreview.Apply(gameObject, _miningBox ? ID.OverlayBlock : Info.id, _baseScale);
    }

    public override void OnStart()
    {
        _pop.Cancel();
        _hitTime = HitPulseDuration;
        _lastHealth = Info.Health;
        transform.localScale = Vector3.one * _baseScale;
    }

    public void SwingIntoPlace() => _pop.Restart(PopFrom);

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (!_miningBox || Info.Destroyed) return;

        if (Info.Health < _lastHealth) _hitTime = 0f;
        _lastHealth = Info.Health;
        _pop.Advance(Time.deltaTime);
        _hitTime = Mathf.Min(HitPulseDuration, _hitTime + Time.deltaTime);

        float progress = Info.MiningProgress;
        float pulse = Mathf.Sin(Time.time * Mathf.Lerp(PulseIdleSpeed, PulseWorkingSpeed, progress)) *
                      Mathf.Lerp(PulseIdleAmplitude, PulseWorkingAmplitude, progress);
        float scale = _baseScale * (1f + pulse) * _pop.Scale;
        if (_hitTime < HitPulseDuration)
            scale += _baseScale * HitPulseAmount * (1f - _hitTime / HitPulseDuration);
        transform.localScale = Vector3.one * scale;
    }

    public void OnActionSecondary(Info info)
    {
        if (Info.id != ID.MiningBox)
        {
            Entity.SpawnItem(Info.id, transform.position);
            Audio.PlaySFX(SfxID.Item, transform.position);
            Info.Destroy();
            return;
        }

        Info.CancelMining();
    }

    public override void Unload()
    {
        Terraform.PendingBlocks.Remove(Vector3Int.FloorToInt(transform.position));
        base.Unload();
    }
} 