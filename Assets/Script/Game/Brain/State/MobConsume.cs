using UnityEngine;

/// <summary>Consuming state: plays the full consume animation, then on finish restores
/// hunger (and health if full) and consumes one consumable item.</summary>
class MobConsume : MobState
{
    public MobConsume() { updateMode = global::Module.UpdateMode.Everyone; }

    private static readonly string[] DockLog =
    {
        "THE DOCK LOG — last entry\n\nThird bell lost past the reef. The company says there is nothing out there.",
        "\"There is. A broken hull on black glass, all round with teeth. I call it Tidewreck.\"\n\nNo name signed.",
    };

    private Item _consumable;

    public override void OnEnterState()
    {
        Info.SpriteToolEffect.localPosition = new Vector3(0.8f, -0.3f, 0);
        _consumable = Info.Equipment?.Info;
        Info.SpeedModifier = 0.25f;
        MobAnim.Play(Info.Animator, MobAnim.ConsumeClip);
    }

    public override void OnUpdateState()
    {
        // Host processes consuming for all entities; client only for owned entities.
        if (!Helper.IsHost() && !Info.IsOwner()) return;
        if (!MobAnim.IsDone(Info.Animator, MobAnim.ConsumeClip)) return;

        Audio.PlaySFX(SfxID.Item, Info.position);
        Consume();
        MobAnim.Idle(Info.Animator);
        Machine.SetState<DefaultState>();
    }

    private void Consume()
    {
        if (_consumable == null ||
            (_consumable.HungerValue <= 0 && _consumable.HealValue <= 0 && _consumable.DamageValue <= 0 &&
             _consumable.MaxHpBonus <= 0 && _consumable.MaxHungerBonus <= 0 &&
             _consumable.MaxStaminaBonus <= 0 && _consumable.StaminaRegenBonus <= 0 && _consumable.MoveSpeedBonus <= 0 &&
             _consumable.Unlocks == DestinationUnlock.None)) return;
        if (Info is not PlayerInfo player) return;

        Tutorial.OnConsume(_consumable.ID);
        if (_consumable.Unlocks == DestinationUnlock.None)
            Info.Machine.GetModule<BarkModule>()?.OnConsume();

        if (_consumable.Unlocks != DestinationUnlock.None && Save.Inst != null)
        {
            Save.Inst.Unlock(_consumable.Unlocks);
            if (Info.IsOwner()) Dialogue.ShowEventChain(DockLog);
        }

        // Permanent max-health boost (cradle of blood) — also heals for the same amount.
        if (_consumable.MaxHpBonus > 0)
        {
            player.BaseHealthMax += _consumable.MaxHpBonus;
            player.HealthMax += _consumable.MaxHpBonus;
            player.ApplyHeal(_consumable.MaxHpBonus);
        }

        // Permanent max-hunger boost (horn of plenty) — also fills hunger for the same amount.
        if (_consumable.MaxHungerBonus > 0)
        {
            player.HungerMax += _consumable.MaxHungerBonus;
            player.Hunger += _consumable.MaxHungerBonus;
        }

        // Permanent max-stamina boost — also fills stamina for the same amount.
        if (_consumable.MaxStaminaBonus > 0)
        {
            player.StaminaMaxBonus += _consumable.MaxStaminaBonus;
            player.Stamina = Mathf.Min(player.StaminaCap, player.Stamina + _consumable.MaxStaminaBonus);
        }

        if (_consumable.StaminaRegenBonus > 0)
            player.StaminaRegenBonus += _consumable.StaminaRegenBonus;

        if (_consumable.MoveSpeedBonus > 0)
            player.UpgradeSpeedBonus = Mathf.Min(Upgrades.MoveSpeedBonusCap, player.UpgradeSpeedBonus + _consumable.MoveSpeedBonus);

        // Direct heal (bandages, cooked mushroom) applies first.
        if (_consumable.HealValue > 0)
            player.ApplyHeal(_consumable.HealValue);

        // Poisonous food (raw deathcap) hurts the eater.
        if (_consumable.DamageValue > 0)
        {
            player.ApplyDamage(_consumable.DamageValue);
            Audio.PlaySFX(SfxID.HitPlayer, Info.position);
        }

        // Restore hunger first; overflow goes to health.
        int hungerGain = Mathf.Min(_consumable.HungerValue, player.HungerMax - player.Hunger);
        player.Hunger += hungerGain;
        int overflow = _consumable.HungerValue - hungerGain;
        if (overflow > 0)
            player.ApplyHeal(overflow);

        // Consume one consumable item from the held slot (cursor when non-empty, else hotbar).
        ItemSlot held = Inventory.Held;
        if (held is { Stack: > 0 })
        {
            held.Stack--;
            if (held.Stack <= 0) held.clear();
            Inventory.RefreshInventory();
        }

        GUIBar.Update();
    }

    public override void OnExitState()
    {
        MobAnim.Idle(Info.Animator);
        Info.SpeedModifier = 1f;
    }
}
