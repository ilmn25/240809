using System.Collections;
using UnityEngine;

/// <summary>Melee attack: telegraph, swing, cooldown. Mobs swing the weapon they have
/// equipped (its projectile is spawned through ProjectileSync) or, when handed a natural
/// weapon and nothing usable is in hand, attack with that and plant their feet while doing
/// it.</summary>
class MobAttackSwing : MobState {

    public MobAttackSwing() { updateMode = global::Module.UpdateMode.Everyone; }

    /// <summary>For mobs that attack with a natural weapon instead of an equipped item.</summary>
    public MobAttackSwing(ProjectileInfo naturalWeapon) : this()
    {
        NaturalWeapon = naturalWeapon;
    }

    /// <summary>Natural weapon this mob attacks with (a beast's bite). Used only when
    /// nothing usable is in hand, so a mob that picked an item up still swings it.</summary>
    public ProjectileInfo NaturalWeapon { get; set; }

    private Item _equipment;
    private CoroutineTask _task;

    protected virtual string Anim => "EquipSwing";
    protected virtual string TelegraphAnim => Anim + "Telegraph";
    protected virtual string CooldownAnim => Anim + "Cooldown";
    protected virtual Vector3 ToolEffectPosition => new Vector3(0.8f, -0.3f, 0);
    protected virtual bool SpendsSwingStamina => true;

    /// <summary>True when this swing uses the mob's own body: it was handed a natural
    /// weapon and has no item with a swing of its own equipped.</summary>
    private bool UsesNaturalWeapon => NaturalWeapon != null && Info.Equipment?.Info.ProjectileInfo == null;

    private IEnumerator Phase(string name, System.Action onStart = null)
    {
        Info.Animator.Play(name, 0, 0f);
        onStart?.Invoke();
        // Wait for the animator to actually enter this clip and play it through. A single
        // AnimatorStateInfo sample right after Play can still report the previous state
        // (the looping idle), whose length would be waited instead of this clip's — a long
        // dead pause between the telegraph and the swing.
        yield return null;
        AnimatorStateInfo state = Info.Animator.GetCurrentAnimatorStateInfo(0);
        while (!state.IsName(name) || state.normalizedTime < 1f)
        {
            yield return null;
            state = Info.Animator.GetCurrentAnimatorStateInfo(0);
        }
    }

    private Vector3 AimPoint =>
        Main.PlayerInfo == Info || Info.Target == null
            ? Info.AimPosition
            : Info.Target.position + Vector3.up * MobInfo.AimBodyHeight;

    protected virtual void Attack()
    {
        if (UsesNaturalWeapon)
        {
            Projectile.Spawn(Info.SpriteToolTrack.position, AimPoint,
                NaturalWeapon, Info.targetHitboxType, Info);
            return;
        }

        if (_equipment?.ProjectileInfo == null || Info.Equipment == null) return;

        Vector3 direction = Info.GetDirection();
        ProjectileSync.SpawnProjectile(Info,
            Info.SpriteToolTrack.position + direction * _equipment.ProjectileOffset,
            AimPoint,
            _equipment.ProjectileInfo,
            Info.targetHitboxType, Info.Equipment.ID, Info.Equipment.Modifier);

        if (_equipment.ProjectileInfo.Lunge > 0f)
            Info.KnockBack(Info.position - direction, _equipment.ProjectileInfo.Lunge, true);
    }

    public override void OnEnterState()
    {
        _task?.Stop();
        _task = null;
        Info.Animator.speed = Main.PlayerInfo == Info ? 0.7f : 0.3f;
        _equipment = Info.Equipment?.Info;
        if (Info is PlayerInfo player && SpendsSwingStamina && !UsesNaturalWeapon)
            player.SpendSwingStamina();
        if (_equipment != null)
            Info.SpriteToolEffect.localPosition = ToolEffectPosition;
        // Armed mobs keep creeping in; natural attackers freeze until the swing is done.
        Info.SpeedModifier = UsesNaturalWeapon ? 0f : 0.25f;
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        yield return Phase(TelegraphAnim);
        Info.Animator.speed = 1f;
        yield return Phase(Anim, Attack);
        Audio.PlaySFX(_equipment?.Sfx ?? SfxID.HitMob, Info.position);
        Info.Animator.speed = (Main.CreativeMode ? 70f : (_equipment?.Speed ?? 1f) * ItemAffixes.SpeedOf(Info.Equipment?.Modifier)) / Info.AttackCooldownMultiplier;
        Info.SpeedModifier = UsesNaturalWeapon ? 0f : 0.8f;
        yield return Phase(CooldownAnim);
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipIdle", 0, 0f);
        Machine.SetState<DefaultState>();
    }

    public override void OnExitState()
    {
        _task?.Stop();
        _task = null;
        Info.Animator.speed = 1f;
        Info.Animator.Play("EquipIdle", 0, 0f);
        Info.SpeedModifier = 1f;
    }
}
