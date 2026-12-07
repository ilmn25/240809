using UnityEngine;

/// <summary>A placeable owl statue that acts as the Guide's home, like a pig house.
/// NPCs aren't saved, so the statue brings the Guide back each new day (or the next
/// time the statue loads) whenever it dies. Right-clicking it shows the controls.</summary>
public class OwlStatueMachine : SpawnerStructureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo()
    {
        return new StructureInfo
        {
            Health = 100,
            Loot = ID.OwlStatue,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
        };
    }

    protected override bool GlowsAtNight => true;
    protected override Color GlowColor => new Color(0.33f, 0.33f, 0.38f);

    /// <summary>Spawns a new guide in the statue's own cell; it walks free on its own.</summary>
    protected override Info SpawnUnit(int index)
        => Entity.Spawn(ID.Guide, Vector3Int.FloorToInt(transform.position));

    public void OnActionSecondary(Info info)
    {
        Dialogue.Target = BuildControlsDialogue();
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }

    private static Dialogue BuildControlsDialogue()
    {
        return new Dialogue { Text = "this is the center of the map" };
    }
}
