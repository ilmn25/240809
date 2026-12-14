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

    private void ShowMissIfNoHit()
    {
        if (Info is not PlayerInfo || Info.SwingConnected) return;

        Vector3 origin = Machine.transform.position;
        float reach = Info.DistAttack;
        Info enemy = EntityScan.FindNearest(origin, reach + 1f, info => IsForwardEnemy(info, origin));
        if (enemy == null) return;

        Vector3 enemyPosition = enemy.Machine.transform.position;
        if (Vector3.SqrMagnitude(enemyPosition - origin) <= reach * reach) return;

        FloatingText.ShowMiss(enemyPosition + Vector3.up * 0.9f);
    }

    private bool IsForwardEnemy(Info info, Vector3 origin)
    {
        if (info is not EnemyInfo enemy || enemy.Destroyed || enemy.Health <= 0) return false;

        Vector3 to = enemy.Machine.transform.position - origin;
        to.y = 0f;
        return Vector3.Dot(to.normalized, Info.GetDirection()) > 0f;
    }

    protected virtual void Attack()
    {
        if (Info.Machine is PlayerMachine { InDimDarkness: true } && Random.value < PlayerMachine.DimMissChance)
        {
            FloatingText.ShowMiss(Info.Target?.position ?? AimPoint);
            return;
        }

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

    private float Haste => Info is PlayerInfo player ? player.SwingSpeedMultiplier : 1f;

    public override void OnEnterState()
    {
        _task?.Stop();
        _task = null;
        bool isPlayer = Info is PlayerInfo;
        Info.Animator.speed = (isPlayer ? 0.7f : 0.3f) * Haste;
        _equipment = Info.Equipment?.Info;
        Info.SwingConnected = false;
        if (Info is PlayerInfo player && SpendsSwingStamina && !UsesNaturalWeapon)
            player.SpendSwingStamina();
        if (_equipment != null)
            Info.SpriteToolEffect.localPosition = ToolEffectPosition;
        // Armed mobs keep creeping in; natural attackers and players hold their ground.
        Info.SpeedModifier = UsesNaturalWeapon || isPlayer ? 0f : 0.25f;
        if (Helper.IsHost() || Info.IsOwner())
            _task = new CoroutineTask(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        yield return Phase(TelegraphAnim);
        Info.Animator.speed = Haste;
        yield return Phase(Anim, Attack);
        ShowMissIfNoHit();
        Audio.PlaySFX(_equipment?.Sfx ?? SfxID.HitMob, Info.position);
        Info.Animator.speed = (Main.CreativeMode ? 70f : (_equipment?.Speed ?? 1f) * ItemAffixes.SpeedOf(Info.Equipment?.Modifier)) * Haste / Info.AttackCooldownMultiplier;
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
