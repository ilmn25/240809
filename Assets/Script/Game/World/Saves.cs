using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class Saves
{
    private const string CompanyFolder = "Companies/";

    public static Saves Inst;

    public List<Save> List = new();

    public static void Initialize()
    {
        Inst = new Saves();
        string root = Helper.SaveDirectory + CompanyFolder;
        if (!Directory.Exists(root)) return;
        foreach (string directory in Directory.GetDirectories(root))
        {
            Save save = Helper.FileLoad<Save>(CompanyFolder + Path.GetFileName(directory) + "/Save");
            if (save != null) Inst.List.Add(save);
        }
        Inst.List.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
    }

    private static string NewId() => DateTime.Now.ToString("yyMMddHHmmssfff");

    public static void DeleteSave(string id)
    {
        if (string.IsNullOrEmpty(id) || Inst == null) return;
        Inst.List.RemoveAll(entry => entry.id == id);
        Helper.DeleteSaveFolder(CompanyFolder + id);
    }

    public static void SaveGame()
    {
        _ = new CoroutineTask(SaveGameCoroutine());
        IEnumerator SaveGameCoroutine()
        {
            yield return new WaitForEndOfFrame();
            SaveGameNow();
        }
    }

    public static void SaveGameNow()
    {
        Save data = Save.Inst;
        if (data == null || !Helper.IsHost() || !World.IsHub) return;
        Ship.Capture();
        if (string.IsNullOrEmpty(data.id)) data.id = NewId();
        Helper.FileSave(data, CompanyFolder + data.id + "/Save");
        Inst.List.RemoveAll(entry => entry.id == data.id);
        Inst.List.Add(data);
    }

    public static void LoadSave(Save entry)
    {
        Save loaded = Helper.FileLoad<Save>(CompanyFolder + entry.id + "/Save");
        if (loaded == null) throw new FileNotFoundException($"Save {entry.id} is missing.");
        loaded.current = GenType.Ship;
        Save.Set(loaded);
    }
}

[Serializable]
public class Save
{
    public static Save Inst { get; private set; }

    public static void Set(Save save)
    {
        if (!ReferenceEquals(Inst, save)) World.Clear();
        Inst = save;
    }

    public string id;
    public int day = 1;
    public int wave;
    // Lighting mood (time of day). Weather phenomena are stored separately so
    // any lighting can share any weather.
    public EnvironmentType weather = EnvironmentType.Sunrise;
    public WeatherPhenomena phenomena;
    public float windDirection;
    [NonSerialized] public GenType current;
    public int destinationIndex;
    public bool umbra;
    public Destination Destination => Destinations.All[destinationIndex];
    public MobDifficulty Difficulty => Destination.Difficulty;
    public WorldDensity Density => Destination.Loot;
    public QuestState quest = new();
    public List<PlayerInfo> players = new();
    /// <summary>Animal companions that trail the party and haul the wagon train. Kept apart
    /// from the party: pets are never controlled and never carry a bag.</summary>
    public List<MobInfo> pets = new();
    public List<Info> shipStructures = new();
    public List<ShipBlock> shipBlocks = new();
    public bool shipRemainsPlaced;
    public bool broadcastShown;

    /// <summary>Which floor of the dungeon the current run is on (1 = first floor below
    /// the surface). Reset whenever a run starts from the surface.</summary>
    public int dungeonDepth = 1;

    public Save(){}

    public int PlayerCount => players.Count;

    public const int DaysPerQuota = 3;
    public const int MaxBellArmor = 3;
    public const int PartySize = 3;

    private const float QuotaGrowth = 1.5f;
    private const int BellArmorBaseCost = 5 * Item.ValueUnit;
    private const int ShipBaseCost = 10 * Item.ValueUnit;
    private const int BellBaseHealth = 60;
    private const int BellHealthPerArmor = 350;

    public int Credit;
    public int BellArmor;
    public int ShipLevel;
    public int QuotaProgress;
    public float PayoutPenalty;
    public DestinationUnlock Unlocked;

    private int QuotaDay => day - 1;
    public int Quota => QuotaFor(QuotaDay / DaysPerQuota);
    public int DaysLeft => DaysPerQuota - 1 - QuotaDay % DaysPerQuota;
    private bool QuotaDeadline => DaysLeft <= 0;
    public bool QuotaDeadlineUnmet => QuotaDeadline && QuotaProgress < Quota;
    public static int QuotaFor(int index) =>
        Mathf.RoundToInt(Dive.BaseQuota * Mathf.Pow(QuotaGrowth, index));

    public int BellArmorCost => (BellArmor + 1) * BellArmorBaseCost;
    public int ShipCost => (ShipLevel + 1) * ShipBaseCost;
    public static int BellHealthFor(int armor) => BellBaseHealth + armor * BellHealthPerArmor;

    public bool CanAfford(int cost) => Credit >= cost;

    public bool Has(DestinationUnlock unlock) => (Unlocked & unlock) == unlock;
    public bool IsUnlocked(Destination destination) => destination.Unlock == DestinationUnlock.None || Has(destination.Unlock);

    public bool Unlock(DestinationUnlock source)
    {
        if (source == DestinationUnlock.None || Has(source)) return false;
        Unlocked |= source;
        return true;
    }

    public void AddCredit(int amount)
    {
        if (amount <= 0) return;
        Credit += amount;
    }

    public bool TryPay(int cost)
    {
        if (cost <= 0) return true;
        if (Credit < cost) return false;
        Credit -= cost;
        return true;
    }

    public void Bank(int credits)
    {
        if (credits <= 0) return;
        Credit += credits;
        QuotaProgress += credits;
    }

    public void Spend(int cost)
    {
        if (cost <= 0) return;
        Credit -= cost;
    }

    public bool TryBuyBellArmor() => TryBuy(ref BellArmor, MaxBellArmor, BellArmorCost);
    public bool TryBuyShip() => TryBuy(ref ShipLevel, Ship.MaxLevel, ShipCost);

    private bool TryBuy(ref int level, int max, int cost)
    {
        if (level >= max || !CanAfford(cost)) return false;
        Spend(cost);
        level++;
        return true;
    }

    public bool CompleteDay()
    {
        bool deadline = QuotaDeadline;
        int quotaIndex = QuotaDay / DaysPerQuota;
        day++;
        if (!deadline) return false;
        if (QuotaProgress >= QuotaFor(quotaIndex))
        {
            QuotaProgress = 0;
            return false;
        }
        return true;
    }

    public void RemovePlayer(PlayerInfo player)
    {
        int index = players.IndexOf(player);
        if (index < 0) return;

        players.RemoveAt(index);
        if (index <= Control.CurrentPlayerIndex)
            Control.CurrentPlayerIndex = Mathf.Max(0, Control.CurrentPlayerIndex - 1);
    }

    /// <param name="gen">World type the save starts in.</param>
    public Save(GenType gen)
    {
        current = gen;
        Vector3 spawnPosition = Gen.Dictionary[gen].GetSpawnPoint();

        for (int i = 0; i < PartySize; i++)
            players.Add(NewPlayer(i, spawnPosition));
    }

    public static PlayerInfo NewPlayer(int index, Vector3 position)
    {
        PlayerInfo player = (PlayerInfo)Entity.CreateInfo(ID.Player, position);
        if (index == 1) player.CharSprite = ID.Yuuri; // the second delver wears the Yuuri sprite
        return player;
    }

    public void SetDestination(Destination destination) => destinationIndex = Array.IndexOf(Destinations.All, destination);
}

[Serializable]
public class ShipBlock
{
    public Vector3Int offset;
    public int block;
}

