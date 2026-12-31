using UnityEngine;

public class CrashedBellMachine : StructureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo()
    {
        return new StructureInfo
        {
            Health = 500,
            MaxHealth = 500,
            Loot = ID.Null,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            SpawnsRubble = false,
            operationType = OperationType.None,
            threshold = 99,
        };
    }

    public void OnActionSecondary(Info info)
    {
        if (Dialogue.Showing) return;
        bool fresh = DiveMeta.Inst != null && DiveMeta.Inst.Unlock(MoonUnlock.CrashedBell);
        Dialogue.Target = new Dialogue
        {
            Text = fresh
                ? "The bell is cracked and half-buried, but its logging wheel still turns. The last entry gives a depth no chart admits to — and a bearing beyond the trench."
                : "The wheel turns without a sound. You already know the way to the Abyssal Deep.",
        };
        Dialogue.Show(true);
        Audio.PlaySFX(fresh ? SfxID.Notification : SfxID.Text, transform.position);
        SwingFromInteraction();
    }
}
