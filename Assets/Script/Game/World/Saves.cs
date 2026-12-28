using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class Saves
{
    public static Saves Inst; 
    public readonly List<Save> List = new();
    private const string SaveDataFile = "Save";
    
    public static void Initialize()
    {
        Inst = Helper.FileLoad<Saves>("SaveList");
        if (Inst == null)
        {
            Inst = new(); 
        }  
        bool shrunk = false;
        foreach (Save entry in Inst.List)
            shrunk |= entry.StripWorldData();
        if (shrunk) SaveList();
    }
    public static void SaveList()
    {
        Helper.FileSave(Inst, "SaveList");
    }

    public static string NewId() => DateTime.Now.ToString("yyMMddHHmmssfff");

    /// <summary>Removes a run's single save from the list and disk.</summary>
    public static void DeleteSave(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        Inst.List.RemoveAll(entry => entry.id == id);
        Helper.DeleteSaveFolder(id);
        SaveList();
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
        if (Dive.Resolved) return;
        Questmaster.Reset();
        EntityStaticLoad.SnapshotActiveToChunks();
        EntityItemLoad.UnloadWorld();
        Save data = Save.Inst;
        foreach (World world in data.worlds.Values) world.PurgeTransientItems();
        if (string.IsNullOrEmpty(data.id)) data.id = NewId();
        Inst.List.RemoveAll(entry => entry.id == data.id);
        Inst.List.Add(data.ToListEntry());
        Helper.FileSave(data, data.Path + SaveDataFile);
        SaveList();
        EntityItemLoad.OnChunkTraverse();
    }
    
    public static void LoadSave(Save save)
    {   
        Save loaded = save.id == null ? save : Helper.FileLoad<Save>(save.Path + SaveDataFile);
        if (loaded == null) throw new FileNotFoundException($"Save {save.id} is missing.");
        Save.Set(loaded);
        Main.PlayerInfo = Save.Inst.players[0];
    }

    /// <summary>Ensures a World exists for every GenType, and drops worlds whose type
    /// no longer exists (e.g. the removed Maw) so old saves keep loading.</summary>
    public static void EnsureWorlds()
    {
        if (Save.Inst == null) return;
        // Saves written before pets existed have no list to spawn companions from.
        Save.Inst.pets ??= new();
        foreach (GenType gen in new List<GenType>(Save.Inst.worlds.Keys))
            if (!Gen.Dictionary.ContainsKey(gen))
                Save.Inst.worlds.Remove(gen);
        if (!Gen.Dictionary.ContainsKey(Save.Inst.current))
            Save.Inst.current = GenType.Abyss;
        foreach (GenType gen in System.Enum.GetValues(typeof(GenType)))
            if (!Save.Inst.worlds.ContainsKey(gen))
                Save.Inst.worlds[gen] = new World(gen);
    }
}

[Serializable]
public class Save
{
    public static Save Inst { get; private set; }

    public static event Action Changed;

    public static void Set(Save save)
    {
        Inst = save;
        Dive.Reset();
        Changed?.Invoke();
    }
    public string Path => id + "\\";
    public string id;
    public int day = 1;
    public int wave;
    // Lighting mood (time of day). Weather phenomena are stored separately so
    // any lighting can share any weather.
    public EnvironmentType weather = EnvironmentType.Sunrise;
    public WeatherPhenomena phenomena;
    public float windDirection;
    public GenType current;
    public int seed;
    /// <summary>The phrase the player typed for the seed, if any (letters only).</summary>
    public string seedText;
    /// <summary>How many mobs spawn and whether hostiles spawn at all.</summary>
    public MobDifficulty difficulty = MobDifficulty.Normal;
    /// <summary>How much scenery the generator scatters over the surface.</summary>
    public WorldDensity density = WorldDensity.Normal;
    /// <summary>Extra enemy difficulty tiers added by the chosen moon.</summary>
    public int enemyTierOffset;
    /// <summary>Real-time length of a full in-game day.</summary>
    public DayLength dayLength = DayLength.Normal;
    /// <summary>Name of the moon this save was started on.</summary>
    public string moonName;
    public QuestState quest = new();
    public List<PlayerInfo> players = new();
    /// <summary>Animal companions that trail the party and haul the wagon train. Kept apart
    /// from the party: pets are never controlled and never carry a bag.</summary>
    public List<MobInfo> pets = new();
    public Dictionary<GenType, World> worlds = new();
    public int playerCount;

    /// <summary>Which floor of the dungeon the current run is on (1 = first floor below
    /// the surface). Reset whenever a run starts from the surface.</summary>
    public int dungeonDepth = 1;
    /// <summary>Clamped floor number: saves written before floors existed read back as 0.</summary>
    public int DungeonDepth => dungeonDepth < 1 ? 1 : dungeonDepth;

    public bool exchangerArrived;
    public GenType exchangerWorld;
    public int exchangerRespawnDay;

    public Save(){}
    public Save(GenType gen) : this(gen, NewGameOptions.Default) {}

    public int PlayerCount => players.Count > 0 ? players.Count : playerCount;

    public Save ToListEntry() => new()
    {
        id = id,
        day = day,
        seed = seed,
        seedText = seedText,
        current = current,
        playerCount = players.Count,
    };

    /// <summary>Drops world and player graphs so a save can be kept in the save list
    /// as metadata only. Returns false when there was nothing to drop.</summary>
    public bool StripWorldData()
    {
        int playerTotal = players?.Count ?? 0;
        if (playerTotal == 0 && (worlds == null || worlds.Count == 0)) return false;
        playerCount = playerTotal;
        players?.Clear();
        worlds?.Clear();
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
    /// <param name="options">Choices made on the New Game screen.</param>
    public Save(GenType gen, NewGameOptions options)
    {
        current = gen;
        seed = options.Seed ?? UnityEngine.Random.Range(1, 1000000);
        seedText = options.SeedText;
        difficulty = options.Moon.Difficulty;
        density = options.Moon.Loot;
        dayLength = options.Moon.DayLength;
        enemyTierOffset = options.Moon.EnemyTierOffset;
        moonName = options.Moon.Name;

        players = new List<PlayerInfo>();
        worlds = new Dictionary<GenType, World>()
        {
            { GenType.Abyss, new World(GenType.Abyss) },
            { GenType.SuperFlat, new World(GenType.SuperFlat) },
            { GenType.Backrooms, new World(GenType.Backrooms) },
            { GenType.Dungeon, new World(GenType.Dungeon) },
            { GenType.Edit, new World(GenType.Edit) },
        };

        Vector3 spawnPosition = worlds[gen].SpawnPoint;

        for (int i = 0; i < Mathf.Clamp(options.Delvers, 1, DiveMeta.MaxDelvers); i++)
        {
            PlayerInfo player = (PlayerInfo)Entity.CreateInfo(ID.Player, spawnPosition);
            if (i == 1) player.CharSprite = ID.Yuuri; // the second delver wears the Yuuri sprite
            players.Add(player);
        }
    }
}

/// <summary>Everything the New Game screen lets the player choose. Kept as one value so
/// <see cref="Save"/>'s constructor doesn't grow an ever-longer parameter list.</summary>
public struct NewGameOptions
{
    /// <summary>Fixed world seed; null picks a random one.</summary>
    public int? Seed;
    /// <summary>Phrase the player typed for the seed, shown in save listings.</summary>
    public string SeedText;
    /// <summary>How many players start in this world (1-3).</summary>
    public int Delvers;
    public Moon Moon;

    public static NewGameOptions Default => new()
    {
        Delvers = 3,
        Moon = Moons.All[0],
    };
}

