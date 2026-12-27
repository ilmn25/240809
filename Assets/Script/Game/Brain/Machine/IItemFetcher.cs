public interface IItemFetcher
{
    /// <summary>Takes the world item this mob just walked to.</summary>
    void PickUp(ItemInfo item);
}
