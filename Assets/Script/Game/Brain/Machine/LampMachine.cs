/// <summary>A placeable lamp. Doesn't need power: right-click toggles its switch.
/// Furniture: placed directly, can't be broken, mallet picks it back up.</summary>
public class LampMachine : FurnitureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo()
    {
        return CreateFurnitureInfo(ID.Lamp, glowOn: true);
    }

    public void OnActionSecondary(Info info)
    {
        if (!(Info is StructureInfo structureInfo)) return;

        structureInfo.GlowOn = !structureInfo.GlowOn;
        Audio.PlaySFX(SfxID.Item, transform.position);
        SwingFromInteraction();

        LampSync.Toggle(this, structureInfo);
    }
}
