using UnityEngine;

/// <summary>A placeable owl statue that acts as the Guide's home, like a pig house.
/// NPCs aren't saved, so the statue brings the Guide back each new day (or the next
/// time the statue loads) whenever it dies — but once the Guide leaves with the
/// party the statue is spent. Right-clicking it shows the controls.</summary>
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
            GlowOn = true,
        };
    }

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(134, 134, 156);

    /// <summary>Spawns a new guide in the statue's own cell; it walks free on its own.</summary>
    protected override Info SpawnUnit(int index)
    {
        Info guideInfo = Entity.Spawn(ID.Guide, Vector3Int.FloorToInt(transform.position));
        if (guideInfo?.Machine is GuideMachine guide) guide.Home = (StructureInfo)Info;
        return guideInfo;
    }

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
