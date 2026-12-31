public class BookshelfMachine : FurnitureMachine, IActionSecondaryInteract
{
    public static Info CreateInfo()
    {
        return CreateFurnitureInfo(ID.Bookshelf);
    }

    public void OnActionSecondary(Info info)
    {
        if (Dialogue.Showing) return;
        bool fresh = DiveMeta.Inst != null && DiveMeta.Inst.Unlock(MoonUnlock.Bookshelf);
        Dialogue.Target = new Dialogue
        {
            Text = fresh
                ? "Behind the false spines: a chart bound in kelp. It marks a drowned library on the Bone Fen."
                : "The same kelp-bound chart. The Bone Fen is still charted.",
        };
        Dialogue.Show(true);
        Audio.PlaySFX(fresh ? SfxID.Notification : SfxID.Text, transform.position);
        SwingFromInteraction();
    }
}
