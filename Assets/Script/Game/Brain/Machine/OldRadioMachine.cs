using UnityEngine;

public class OldRadioMachine : FurnitureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo()
    {
        return CreateFurnitureInfo(ID.OldRadio);
    }

    public void OnActionSecondary(Info info)
    {
        if (Dialogue.Showing) return;
        bool fresh = DiveMeta.Inst != null && DiveMeta.Inst.Unlock(MoonUnlock.Radio);
        Dialogue.Target = new Dialogue
        {
            Text = fresh
                ? "The dial catches a frequency that shouldn't exist. Through the static a voice counts down, then gives a bearing into the Trench."
                : "The radio hums the same old numbers. The Trench is still charted.",
        };
        Dialogue.Show(true);
        Audio.PlaySFX(fresh ? SfxID.Notification : SfxID.Text, transform.position);
        SwingFromInteraction();
    }
}
