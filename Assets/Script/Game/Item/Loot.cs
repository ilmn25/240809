using UnityEngine;
using System.Collections.Generic;
public class LootEntry
{
    public float Chance;
    public float Amount;
    public List<ID> ItemIDs;
    /// <summary>Whether this entry is a valuable find worth calling out in floating text.</summary>
    public bool Rare;

    public LootEntry(float chance, int amount, params ID[] itemIDs) : this(chance, amount, false, itemIDs) { }

    public LootEntry(float chance, int amount, bool rare, params ID[] itemIDs)
    {
        Chance = chance;
        Amount = amount;
        Rare = rare;
        ItemIDs = new List<ID>(itemIDs);
    }
}

public class Loot
{ 
    private const float JackpotChance = 1f / 400f;

    private static readonly ID[] Jackpots =
    {
        ID.DiamondAxe, ID.Pistol, ID.LongBow, ID.StarCompass, ID.UnheardBell,
        ID.SunSphere, ID.CradleOfBlood, ID.HornOfPlenty, ID.Everlung, ID.Windstep, ID.SecondWind,
        ID.PetrifiedDelver, ID.ThousandMenWedge,
    };

    private static readonly Dictionary<ID, Loot> Dictionary = new Dictionary<ID, Loot>();
    private readonly List<LootEntry> _table = new List<LootEntry>(); 
    public Loot(ID id)
    {
        Dictionary.Add(id, this);
    }

    public static Loot Gettable(ID id)
    {
        return Dictionary[id];
    }

    public static bool TryGet(ID id, out Loot loot)
    {
        return Dictionary.TryGetValue(id, out loot);
    }
     
    public void Add(float chance, int amount, params ID[] itemIDs)
    {
        _table.Add(new LootEntry(chance, amount, itemIDs));
    }

    /// <summary>Add an entry whose drops are announced with a "Rare find!" callout.</summary>
    public void AddRare(float chance, int amount, params ID[] itemIDs)
    {
        _table.Add(new LootEntry(chance, amount, true, itemIDs));
    }

    private IEnumerable<(ID Item, bool Rare)> Roll()
    {
        foreach (LootEntry entry in _table)
        {
            for (int i = 0; i < entry.Amount; i++)
            {
                if (Random.value > entry.Chance) continue;
                yield return (entry.ItemIDs[Random.Range(0, entry.ItemIDs.Count)], entry.Rare);
            }
        }
    }

    private static ItemSlot CreateDrop(ID itemID, bool lucky, out bool jackpot)
    {
        jackpot = lucky && Random.value < JackpotChance;
        if (jackpot)
            itemID = Jackpots[Random.Range(0, Jackpots.Length)];

        ItemSlot slot = new ItemSlot(itemID);
        ItemAffixes.ApplyLoot(slot);
        return slot;
    }

    public bool Spawn(Vector3 position, bool lucky = false)
    {
        bool dropped = false;
        foreach (var (itemID, rare) in Roll())
        {
            dropped = true;
            ItemSlot slot = CreateDrop(itemID, lucky, out bool jackpot);
            Entity.SpawnItem(slot, position, stackOnSpawn: false);
            AnnounceRare(position, slot, rare || jackpot);
        }
        return dropped;
    }

    public void SpawnOneRandom(Vector3 position)
    {
        if (_table.Count == 0) return;

        LootEntry entry = _table[Random.Range(0, _table.Count)];
        // Bonus rolls never hand out a rare entry; those only come from their authored chance.
        if (entry.Rare) return;
        ID itemID = entry.ItemIDs[Random.Range(0, entry.ItemIDs.Count)];
        ItemSlot slot = CreateDrop(itemID, false, out _);
        Entity.SpawnItem(slot, position, stackOnSpawn: false);
    }

    public void SpawnBurned(Vector3 position)
    {
        foreach (var (itemID, _) in Roll())
            Entity.SpawnItem(BurnUtil.BurnResultOf(itemID), position, stackOnSpawn: false);
    }

    public void AddToContainer(Storage storage)
    {
        foreach (var (itemID, _) in Roll())
            storage.AddItem(CreateDrop(itemID, true, out _));
    }

    public void AddOneRandom(Storage storage)
    {
        if (_table.Count == 0) return;

        LootEntry entry = _table[Random.Range(0, _table.Count)];
        ID itemID = entry.ItemIDs[Random.Range(0, entry.ItemIDs.Count)];
        storage.AddItem(CreateDrop(itemID, true, out _));
    }

    private static void AnnounceRare(Vector3 position, ItemSlot slot, bool flaggedRare)
    {
        if (slot?.Info == null) return;
        bool rare = flaggedRare || slot.Info.Rarity >= ItemRarity.Rare || Trade.Tier(slot.ID) >= WorthTier.Rare;
        if (!rare) return;

        FloatingText.ShowRare(position, slot);
        Particle.Create(position + Vector3.up * 0.5f, Particles.Spark, true);
    }
}