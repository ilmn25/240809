using UnityEngine;

/// <summary>Holds a shield: when the target closes in it plants itself, gaining
/// defense and ignoring knockback for a moment, then swipes.</summary>
public class ShielderMachine : HostileMeleeMachine
{
    private const float BraceRange = 3.5f;
    private const float BraceTime = 1.2f;
    private const float BraceCooldown = 3.5f;
    private const int BraceDefense = 2;
    private const float BraceKnockbackResistance = 0.2f;

    private float _timer;
    private bool _braced;
    private int _defenseBefore;
    private float _resistanceBefore;

    public override void OnUpdate()
    {
        if (_braced)
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f) EndBrace();
            return;
        }

        if (_timer > 0f)
        {
            _timer -= Time.deltaTime;
            base.OnUpdate();
            return;
        }

        if (!Helper.IsHost() || !IsCurrentState<DefaultState>() || Info.Target == null ||
            Info.Target.Destroyed)
        {
            base.OnUpdate();
            return;
        }

        if (Vector3.Distance(Info.Target.position, transform.position) <= BraceRange)
            BeginBrace();

        base.OnUpdate();
    }

    private void BeginBrace()
    {
        _braced = true;
        _timer = BraceTime;
        _defenseBefore = Info.Defense;
        _resistanceBefore = Info.KnockBackResistance;
        Info.Defense = _defenseBefore + BraceDefense;
        Info.KnockBackResistance = BraceKnockbackResistance;
        Info.SpeedModifier = 0f;
        Info.Animator.Play("EquipSwingTelegraph", 0, 0f);
        Particle.Create(Machine.transform.position + Vector3.up * 0.5f, Particles.Spark, false);
    }

    private void EndBrace()
    {
        _braced = false;
        _timer = BraceCooldown;
        Info.Defense = _defenseBefore;
        Info.KnockBackResistance = _resistanceBefore;
        Info.SpeedModifier = 1f;
        Info.Animator.Play("EquipIdle", 0, 0f);
    }
}
