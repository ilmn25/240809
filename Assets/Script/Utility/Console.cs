using UnityEngine;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using Mirror;
using TMPro;

public class Console : MonoBehaviour
{
    private static readonly LineRenderer[] _lines = new LineRenderer[13];
    public static bool IsTyping = false;
    private static string _input = "";
    private static int _cursorPos = 0;
    public static string Output = "";
    private static bool _showInfo = false;
    public static int OutputTimer = 0;
    private static string[] _command;  
    private static bool _menuTextActive;
    private static readonly List<string> _history = new ();
    private static int _historyIndex = -1;

    private const int SuggestionColumns = 5;
    private const int SuggestionPageSize = 20;
    private const int SuggestionColumnGap = 2;
    private const float DefaultMonoAdvanceEm = 0.75f;
    private static readonly string[] CommandNames =
    {
        "air", "carriage", "day", "delver", "edit", "flat", "fly", "fps", "horse",
        "ip", "pet", "save", "set", "shake", "skip", "t", "time", "tp", "weather", "world"
    };
    private static readonly string[] WeatherNames = BuildWeatherNames();
    private static readonly string[] TimeNames = BuildTimeNames();
    private static readonly string[] SetCommands = { "1", "2", "move", "move1", "move2", "copy", "save", "paste", "fill" };
    private static readonly string[] PasteFlags = { "c" };
    private static string[] _idNames;
    private static string[] IdNames => _idNames ??= BuildIdNames();
    private static readonly string[] GenNames = Enum.GetNames(typeof(GenType));
    private static readonly List<string> _addedSetPieceNames = new ();
    private static string[] _setPieceNames;
    private static List<string> _completionMatches;
    private static int _completionIndex = -1;
    private static int _completionStart;
    private static int _completionEnd;
    
    private static float _fps = 0.0f;
    private static int _frameCount = 0;
    private static float _elapsedTime = 0.0f;
    private static void FPS()
    {
        _frameCount++;
        _elapsedTime += Time.unscaledDeltaTime;

        if (_elapsedTime >= 1.0f)
        {
            _fps = _frameCount / _elapsedTime;
            _frameCount = 0;
            _elapsedTime = 0.0f;
        }
    }
    void Start()
    {
        WireframeBox.CreateLines(_lines, null, "WireEdge", WireframeBox.CreateMaterial(),
            Helper.GetColor(101, 103, 155), 0.05f, true);

        HideLines();
    }
    private static void HideLines()
    {
        WireframeBox.Hide(_lines);
    }
    void Update()
    { 
        if (_showInfo) FPS();
        if (IsTyping)
        {
            string snapshotInput = _input;
            int snapshotCursor = _cursorPos;

            foreach (char c in Input.inputString)
            {
                if (c == '\b')
                {
                    if (_cursorPos > 0)
                    {
                        _input = _input.Remove(_cursorPos - 1, 1);
                        _cursorPos--;
                    }
                }
                else if (c == '\n' || c == '\r')
                {
                    ProcessInput();
                    IsTyping = false;
                }
                else if (c >= ' ')
                {
                    _input = _input.Insert(_cursorPos, c.ToString());
                    _cursorPos++;
                }
            }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                        Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (ctrl && Input.GetKeyDown(KeyCode.C))
            {
                GUIUtility.systemCopyBuffer = _input;
            }
            else if (ctrl && Input.GetKeyDown(KeyCode.V))
            {
                string clip = GUIUtility.systemCopyBuffer;
                if (!string.IsNullOrEmpty(clip))
                {
                    clip = clip.Replace("\r", " ").Replace("\n", " ");
                    _input = _input.Insert(_cursorPos, clip);
                    _cursorPos += clip.Length;
                }
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                _cursorPos = Mathf.Max(0, _cursorPos - 1);
            }
            if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                _cursorPos = Mathf.Min(_input.Length, _cursorPos + 1);
            }
            if (Input.GetKeyDown(KeyCode.Delete))
            {
                if (_cursorPos < _input.Length)
                    _input = _input.Remove(_cursorPos, 1);
            }

            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                if (_history.Count > 0)
                {
                    if (_historyIndex == -1)
                        _historyIndex = _history.Count;
                    if (_historyIndex > 0)
                        _historyIndex--;
                    _input = _history[_historyIndex];
                    _cursorPos = _input.Length;
                }
            }
            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                if (_history.Count > 0 && _historyIndex != -1)
                {
                    _historyIndex++;
                    if (_historyIndex >= _history.Count)
                    {
                        _historyIndex = -1;
                        _input = string.Empty;
                    }
                    else
                    {
                        _input = _history[_historyIndex];
                    }
                    _cursorPos = _input.Length;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                IsTyping = false;
                _input = string.Empty;
                _cursorPos = 0;
                _historyIndex = -1;
            }

            if (_input != snapshotInput || _cursorPos != snapshotCursor)
                ResetCompletion();

            if (Input.GetKeyDown(KeyCode.Tab))
                CycleCompletion();

            ShowConsoleText(BuildConsoleText(_input.Insert(_cursorPos, "|"), BuildSuggestionLine()));
        }
        else if (OutputTimer > 0 || _showInfo)
        {
            if (OutputTimer > 0) OutputTimer--;
            ShowConsoleText(BuildConsoleText(null));
        }
        else
        {
            HideConsoleText();
        }

        if (Input.GetKeyDown(KeyCode.Slash))
        {
            IsTyping = true;
            _input = "";
            _cursorPos = 0;
            ResetCompletion();
        }

        if (Input.GetKeyDown(KeyCode.F2)) _showInfo = !_showInfo;

        UpdateSetPieceLines();
    }

    private static string BuildConsoleText(string inputLine, string suggestions = null)
    {
        string info = "";
        if (_showInfo && Main.PlayerInfo != null)
        {
            Vector3Int pos = Vector3Int.FloorToInt(Main.PlayerInfo.position);
            info = $"FPS: {Mathf.Ceil(_fps)}\nX:{pos.x} Y:{pos.y} Z:{pos.z}\n";
        }
        return info + (inputLine != null ? "> " + inputLine + "\n" : "") + (suggestions ?? "") + Output;
    }

    private static void CycleCompletion()
    {
        if (_completionMatches == null)
        {
            BeginCompletion();
            return;
        }
        _completionIndex = (_completionIndex + 1) % _completionMatches.Count;
        ApplyCompletion();
    }

    private static void BeginCompletion()
    {
        GetToken(_input, _cursorPos, out int start, out int end, out string[] previous, out string prefix);
        List<string> matches = GetCandidates(previous, prefix);
        if (matches.Count == 0) return;
        _completionMatches = matches;
        _completionIndex = 0;
        _completionStart = start;
        _completionEnd = end;
        ApplyCompletion();
    }

    private static void ApplyCompletion()
    {
        string candidate = _completionMatches[_completionIndex];
        if (_completionMatches.Count == 1) candidate += " ";
        _input = _input.Substring(0, _completionStart) + candidate + _input.Substring(_completionEnd);
        _completionEnd = _completionStart + candidate.Length;
        _cursorPos = _completionEnd;
    }

    private static void ResetCompletion()
    {
        _completionMatches = null;
        _completionIndex = -1;
    }

    private static string BuildSuggestionLine()
    {
        List<string> matches = _completionMatches;
        int selected = _completionIndex;
        if (matches == null)
        {
            GetToken(_input, _cursorPos, out _, out _, out string[] previous, out string prefix);
            matches = GetCandidates(previous, prefix);
            selected = -1;
        }
        if (matches.Count == 0) return "";

        int page = selected < 0 ? 0 : selected / SuggestionPageSize;
        int start = page * SuggestionPageSize;
        int end = Mathf.Min(matches.Count, start + SuggestionPageSize);

        float monoEm = MonoAdvanceEm(matches, start, end);
        int columns = FitSuggestionColumns(matches, start, end, monoEm);
        string grid = BuildSuggestionGrid(matches, start, end, selected, columns, monoEm);
        if (end < matches.Count) grid += "\n...";
        return grid + "\n";
    }

    private static string BuildSuggestionGrid(List<string> matches, int start, int end, int selected, int columns, float monoEm)
    {
        int count = end - start;
        columns = Mathf.Min(columns, count);
        int rows = (count + columns - 1) / columns;
        int[] widths = SuggestionColumnWidths(matches, start, end, columns);

        StringBuilder grid = new StringBuilder();
        grid.Append("<mspace=").Append(monoEm.ToString("0.###", CultureInfo.InvariantCulture)).Append("em>");
        for (int row = 0; row < rows; row++)
        {
            if (row > 0) grid.Append('\n');
            for (int column = 0; column < columns; column++)
            {
                int i = row * columns + column;
                if (i >= count) break;
                if (column > 0) grid.Append(' ', SuggestionColumnGap);
                AppendSuggestionCell(grid, matches[start + i], start + i == selected, widths[column] + 2);
            }
        }
        grid.Append("</mspace>");
        return grid.ToString();
    }

    private static int[] SuggestionColumnWidths(List<string> matches, int start, int end, int columns)
    {
        int count = end - start;
        int[] widths = new int[columns];
        for (int i = 0; i < count; i++)
        {
            int column = i % columns;
            widths[column] = Mathf.Max(widths[column], matches[start + i].Length);
        }
        return widths;
    }

    private static void AppendSuggestionCell(StringBuilder grid, string name, bool selected, int width)
    {
        if (selected) grid.Append('[').Append(name).Append(']');
        else grid.Append(' ').Append(name).Append(' ');
        grid.Append(' ', width - name.Length - 2);
    }

    private static int FitSuggestionColumns(List<string> matches, int start, int end, float monoEm)
    {
        int count = end - start;
        int maxColumns = Mathf.Min(SuggestionColumns, count);
        float charWidth = monoEm * Main.GUIConsole.fontSize;
        float available = Main.GUIConsole.rectTransform.rect.width;
        if (charWidth <= 0f || available <= 0f) return maxColumns;

        int maxChars = Mathf.FloorToInt(available / charWidth) - 1;
        for (int columns = maxColumns; columns > 1; columns--)
        {
            int[] widths = SuggestionColumnWidths(matches, start, end, columns);
            int chars = SuggestionColumnGap * (columns - 1);
            foreach (int width in widths) chars += width + 2;
            if (chars <= maxChars) return columns;
        }
        return 1;
    }

    private static float MonoAdvanceEm(List<string> matches, int start, int end)
    {
        TMP_FontAsset font = Main.GUIConsole.font;
        Dictionary<uint, TMP_Character> lookup = font != null ? font.characterLookupTable : null;
        if (lookup == null) return DefaultMonoAdvanceEm;

        float maxAdvance = 0f;
        for (int i = start; i < end; i++)
            foreach (char c in matches[i])
                if (lookup.TryGetValue(c, out TMP_Character character))
                    maxAdvance = Mathf.Max(maxAdvance, character.glyph.metrics.horizontalAdvance);

        if (maxAdvance <= 0f) return DefaultMonoAdvanceEm;
        return Mathf.Clamp(maxAdvance / font.faceInfo.pointSize, 0.25f, 1.5f);
    }

    private static void GetToken(string input, int cursorPos, out int start, out int end, out string[] previous, out string prefix)
    {
        start = cursorPos;
        while (start > 0 && input[start - 1] != ' ') start--;
        end = cursorPos;
        while (end < input.Length && input[end] != ' ') end++;
        prefix = input.Substring(start, cursorPos - start);
        previous = start == 0
            ? Array.Empty<string>()
            : input.Substring(0, start).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static List<string> GetCandidates(string[] previous, string prefix)
    {
        List<string> matches = new List<string>();
        if (previous.Length == 0)
        {
            AddMatches(matches, CommandNames, prefix);
            foreach (string name in IdNames)
                if (!matches.Exists(m => m.Equals(name, StringComparison.OrdinalIgnoreCase)) &&
                    name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    matches.Add(name);
            return matches;
        }

        string[] source = GetArgumentCandidates(previous[0], previous, previous.Length - 1);
        if (source != null) AddMatches(matches, source, prefix);
        return matches;
    }

    private static void AddMatches(List<string> matches, string[] source, string prefix)
    {
        foreach (string value in source)
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) matches.Add(value);
    }

    private static string[] GetArgumentCandidates(string command, string[] previous, int argIndex)
    {
        switch (command)
        {
            case "weather":
                return WeatherNames;
            case "time":
                return argIndex == 0 ? TimeNames : null;
            case "world":
                return argIndex == 0 ? GenNames : null;
            case "set":
                return SetArgumentCandidates(previous, argIndex);
            case "edit":
                return argIndex == 0 ? EditTargets() : null;
            default:
                return null;
        }
    }

    private static string[] SetArgumentCandidates(string[] previous, int argIndex)
    {
        if (argIndex == 0) return SetCommands;
        if (previous.Length < 2) return null;
        string sub = previous[1];
        if (argIndex == 1)
        {
            if (sub == "save") return SetPieceNames();
            if (sub == "paste") return PasteTargets();
            if (sub == "fill") return IdNames;
            return null;
        }
        if (argIndex == 2 && sub == "paste") return PasteFlags;
        return null;
    }

    private static string[] SetPieceNames()
    {
        if (_setPieceNames == null)
        {
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TextAsset asset in Resources.LoadAll<TextAsset>("Set")) names.Add(asset.name);
            foreach (string name in _addedSetPieceNames) names.Add(name);
            _setPieceNames = new string[names.Count];
            names.CopyTo(_setPieceNames);
            Array.Sort(_setPieceNames, StringComparer.OrdinalIgnoreCase);
        }
        return _setPieceNames;
    }

    private static string[] PasteTargets()
    {
        string[] names = SetPieceNames();
        string[] targets = new string[names.Length + 1];
        Array.Copy(names, targets, names.Length);
        targets[names.Length] = ".";
        return targets;
    }

    private static string[] EditTargets()
    {
        string[] names = SetPieceNames();
        string[] targets = new string[names.Length + 1];
        targets[0] = "save";
        Array.Copy(names, 0, targets, 1, names.Length);
        return targets;
    }

    private static void RegisterSetPieceName(string name)
    {
        if (!_addedSetPieceNames.Contains(name)) _addedSetPieceNames.Add(name);
        _setPieceNames = null;
    }

    private static string[] BuildIdNames()
    {
        List<string> names = new List<string>();
        foreach (string name in Enum.GetNames(typeof(ID)))
        {
            if (!Enum.TryParse(name, out ID id)) continue;
            if (Entity.Dictionary.ContainsKey(id) || Item.GetItem(id) != null) names.Add(name);
        }
        return names.ToArray();
    }

    private static string[] BuildWeatherNames()
    {
        List<string> names = new List<string>();
        foreach (string name in Enum.GetNames(typeof(WeatherPhenomena)))
        {
            if (name == nameof(WeatherPhenomena.Clear)) continue;
            string lower = name.ToLowerInvariant();
            if (!names.Contains(lower)) names.Add(lower);
        }
        return names.ToArray();
    }

    private static string[] BuildTimeNames()
    {
        List<string> names = new List<string> { "auto", "dawn", "dusk" };
        foreach (string name in Enum.GetNames(typeof(EnvironmentType)))
        {
            if (name == nameof(EnvironmentType.None)) continue;
            if (!names.Exists(existing => existing.Equals(name, StringComparison.OrdinalIgnoreCase)))
                names.Add(name);
        }
        return names.ToArray();
    }

    private static void UpdateSetPieceLines()
    {
        if (!Main.CreativeMode || !Main.Player) return;

        _lines[12].SetPosition(0, Main.PlayerInfo.position);
        _lines[12].SetPosition(1, Main.PlayerInfo.position + new Vector3(1, 0, 1));
        
        if (SetPiece.Pos1 == Vector3Int.zero || SetPiece.Pos2 == Vector3Int.zero) return;
        
        Vector3 min = Vector3.Min(SetPiece.Pos1, SetPiece.Pos2);
        Vector3 max = Vector3.Max(SetPiece.Pos1, SetPiece.Pos2) + Vector3Int.one;
        WireframeBox.SetBounds(_lines, min, max);
    }
 
    private static void ProcessInput()
    {
        // add to history
        if (!string.IsNullOrWhiteSpace(_input))
        {
            _history.Add(_input);
            _historyIndex = -1;
        }

        _command = _input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (_command.Length == 0)
        {
            _input = string.Empty;
            _cursorPos = 0;
            return;
        }
        Audio.PlaySFX(SfxID.Notification);
        switch (_command[0])
        {
            case "tp":
                Teleport();
                break; 
            case "t":
                Gather();
                break; 
            case "weather":
                SetWeather();
                break;
            case "time":
                SetTime();
                break;
            case "day":
                SetDay();
                break;
            case "skip":
                SkipDays();
                break;
            case "set":
                SetPieceCommands();
                break; 
            case "edit":
                EditSetPiece();
                break; 
            case "air":
                Print(NavMap.Get(Vector3Int.FloorToInt(Main.PlayerInfo.position)) == NavMap.Air ? "is air" : "not air");
                break;  
            case "fly":
                Main.Fly = !Main.Fly;
                break;   
            case "world":
                if (_command.Length > 1 && Enum.TryParse(_command[1], true, out GenType genType))
                {
                    Scene.SwitchWorld(genType);
                    Print($"switched to {genType}");
                }
                else
                {
                    Print("Usage: world <" + string.Join("|", GenNames) + ">");
                }
                break;
            case "fps": 
                Application.targetFrameRate = int.Parse(_command[1]);
                break;  
            case "shake": 
                if (_command.Length == 4 &&
                    float.TryParse(_command[1], out float shakeSpeed) &&
                    float.TryParse(_command[2], out float shakeStrength) &&
                    float.TryParse(_command[3], out float shakeDuration))
                {
                    ScreenShake.Shake(shakeSpeed, shakeStrength, shakeDuration);
                }
                else if (_command.Length == 3 &&
                    float.TryParse(_command[1], out float shakeMagnitude) &&
                    float.TryParse(_command[2], out float shakeTime))
                {
                    ScreenShake.Shake(40f, shakeMagnitude, shakeTime);
                }
                break;   
            case "delver":
                SpawnDelver();
                break;
            case "pet":
                SpawnPet();
                break;
            case "horse":
                SpawnHorse();
                break;
            case "carriage":
                SpawnCarriage();
                break;
            case "ip":
                PrintIP();
                break;
            case "save": 
                Print("saved");  
                Saves.SaveGame(); 
                break;     
            default: 
                if (Enum.TryParse(_command[0], true, out ID _)) SpawnEntityOrItem();
                else SendNetworkMessage();
                break;  
        } 

        // reset input and cursor so next invocation starts fresh
        _input = string.Empty;
        _cursorPos = 0;
    }
  
    private static void SendNetworkMessage()
    {
        string text = _input.Trim();
        if (!NetworkClient.isConnected)
        {
            Print("Not connected to host.");
            return;
        }

        Chat.SendClientTextMessage(text);
    }

    private static void SetWeather()
    {
        if (_command.Length < 2)
        {
            Print("usage: weather <" + string.Join("|", WeatherNames) + "> [...]");
            return;
        }

        WeatherPhenomena phenomena = WeatherPhenomena.Clear;
        for (int i = 1; i < _command.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(_command[i])) continue;
            if (!Enum.TryParse(_command[i], true, out WeatherPhenomena part))
            {
                Print("unknown weather: " + _command[i]);
                return;
            }
            phenomena |= part;
        }

        Print(Weather.Set(phenomena)
            ? "weather: " + phenomena
            : "only the host can change the weather");
    }

    private static void SetDay()
    {
        if (_command.Length < 2 || !int.TryParse(_command[1], out int day) || day < 1)
        {
            Print("usage: day <number>");
            return;
        }
        if (!Helper.IsHost())
        {
            Print("only the host can change the day");
            return;
        }
        if (Save.Inst == null)
        {
            Print("No active game.");
            return;
        }

        Save.Inst.day = day;
        Print($"day: {day} ({Seasons.Current})");
    }

    private static void SkipDays()
    {
        if (_command.Length < 2 ||
            !float.TryParse(_command[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float days) || days <= 0f)
        {
            Print("usage: skip <days>");
            return;
        }
        if (!Helper.IsHost())
        {
            Print("only the host can change the day");
            return;
        }
        if (Save.Inst == null)
        {
            Print("No active game.");
            return;
        }

        Environment.AdvanceTime(days);
        Print($"day: {Save.Inst.day} ({Seasons.Current})");
    }

    private static void SetTime()
    {
        if (_command.Length < 2)
        {
            Print("usage: time <" + string.Join("|", TimeNames) + ">");
            return;
        }
        if (Save.Inst == null)
        {
            Print("No active game.");
            return;
        }

        string value = _command[1];
        if (value.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            Environment.Release();
            Print("time: auto");
            return;
        }

        if (!Enum.TryParse(value, true, out EnvironmentType type) || type == EnvironmentType.None)
        {
            Print("unknown time: " + value);
            return;
        }

        Environment.Snap(type);
        Environment.AlignCycle(type);
        Print("time: " + type);
    }

    private static void PrintIP()
    { 
        string ip = null;
        try
        {
            using (var client = new System.Net.WebClient())
            {
                ip = client.DownloadString("https://api.ipify.org").Trim();
            }
        }
        catch { }
        Print($"Host IP: {ip}");
    }

    public static void Print(string output)
    {
        Output = output + "\n" + Output;
        OutputTimer = 600;
    }

    // Renders the console's input/output through the shared menu text object
    // instead of drawing its own OnGUI text.
    private static void ShowConsoleText(string text)
    {
        if (Main.GUIConsole == null) return;
        _menuTextActive = true;
        if (!Main.GUIConsole.gameObject.activeSelf)
            Main.GUIConsole.gameObject.SetActive(true);
        Main.GUIConsole.text = text;
    }

    private static void HideConsoleText()
    {
        if (Main.GUIConsole == null || !_menuTextActive) return;
        _menuTextActive = false;
        Main.GUIConsole.gameObject.SetActive(false);
    }
    
    private static void SpawnEntityOrItem()
    {
        if (!Enum.TryParse(_command[0], true, out ID id)) return;
        int count;
        if (_command.Length <= 1) count = 1;
        else if (!int.TryParse(_command[1], out count)) return;

        if (!Entity.Dictionary.ContainsKey(id))
        {
            Main.PlayerInfo.Storage.CreateAndAddItem(id, count);
            Inventory.RefreshInventory();
            return;
        }

        for (int i = 0; i < count; i++)
            Entity.Spawn(id, Vector3Int.FloorToInt(Main.PlayerInfo.position));
    }

    /// <summary>Spawns an AI-only "delver" (a player-like entity that is never
    /// human-controlled) near the current player and persists it in the save's
    /// player list, so it survives save/load like a party member.</summary>
    private static void SpawnDelver()
    {
        if (Save.Inst == null || Main.PlayerInfo == null)
        {
            Print("No active game.");
            return;
        }
        Vector3 pos = Main.PlayerInfo.position + Vector3.right * 1.5f;
        DelverMachine.Spawn(pos);
        Print("Delver joined the world (AI-only, persisted on save).");
    }

    /// <summary>Spawns a pet near the current player and keeps it in the save's pet list, so
    /// it follows the party across saves and worlds.</summary>
    private static void SpawnPet() =>
        SpawnCompanion(ID.Pet, "Pet joined the party (bites; pulls the carriage; persisted on save).");

    /// <summary>Spawns a horse pet — the same companion as a dog, but a far stronger
    /// puller for the party's carriage.</summary>
    private static void SpawnHorse() =>
        SpawnCompanion(ID.Horse, "Horse joined the party (hauls the carriage hard; persisted on save).");

    private static void SpawnCompanion(ID id, string message)
    {
        if (Save.Inst == null || Main.PlayerInfo == null)
        {
            Print("No active game.");
            return;
        }
        Info pet = Entity.Spawn(id, Vector3Int.FloorToInt(Main.PlayerInfo.position + Vector3.left * 1.5f));
        Save.Inst.pets.Add((MobInfo)pet);
        Print(message);
    }

    /// <summary>Spawns the party's carriage beside the current player. It stores loot the
    /// allies haul in, and only moves while a pet is in range to pull it.</summary>
    private static void SpawnCarriage()
    {
        if (Save.Inst == null || Main.PlayerInfo == null)
        {
            Print("No active game.");
            return;
        }
        Entity.Spawn(ID.Carriage, Vector3Int.FloorToInt(Main.PlayerInfo.position + Vector3.right * 2f));
        Print("Carriage arrived (allies haul loot into it; a pet must pull it).");
    }

    private static void Teleport()
    {
        if (_command.Length < 4 ||
            !int.TryParse(_command[1], out int x) ||
            !int.TryParse(_command[2], out int y) ||
            !int.TryParse(_command[3], out int z)) return;
        
        Main.PlayerInfo.Machine.transform.position += new Vector3(x, y, z);
    }
    private static void Gather()
    {
        foreach (PlayerInfo info in Save.Inst.players)
        {
            info.position = Main.PlayerInfo.Machine.transform.position;
            if (info.Machine) info.Machine.transform.position = Main.PlayerInfo.Machine.transform.position;
        }
    } 

    private static Chunk _chunk;
    private static void SetPieceCommands()
    {
        if (_command.Length < 2)
        {
            Main.CreativeMode = !Main.CreativeMode;
            if (!Main.CreativeMode) HideLines();
            Print("creative mode: " + Main.CreativeMode);
        }
        else if (_command[1] == "1")
        { 
            SetPiece.Pos1 = SetPosition(SetPiece.Pos1,  new Vector3Int(1, 0, 1));
            Print("set as corner 1" + SetPiece.Pos1); 
        }  
        else if (_command[1] == "2")
        { 
            SetPiece.Pos2 = SetPosition(SetPiece.Pos2,  new Vector3Int(-1, 0, -1));
            Print("set as corner 2:" + SetPiece.Pos2); 
        }  
        else if (_command[1] == "move")
        {
            if (TryParseDelta(out Vector3Int delta))
            {
                SetPiece.Pos1 += delta;
                SetPiece.Pos2 += delta;
                Print($"moved bounding box by {delta}: {SetPiece.Pos1} .. {SetPiece.Pos2}");
            }
        }
        else if (_command[1] == "move1")
        {
            if (TryParseDelta(out Vector3Int delta))
            {
                SetPiece.Pos1 += delta;
                Print($"moved corner 1 by {delta}: {SetPiece.Pos1}");
            }
        }
        else if (_command[1] == "move2")
        {
            if (TryParseDelta(out Vector3Int delta))
            {
                SetPiece.Pos2 += delta;
                Print($"moved corner 2 by {delta}: {SetPiece.Pos2}");
            }
        }
        else if (_command[1] == "copy")
        {
            EntityStaticLoad.SnapshotActiveToChunks();
            _chunk = SetPiece.Copy();
            Print("copied"); 
        } 
        else if (_command[1] == "save")
        {
            SetPiece.SaveSetPieceFile(_chunk, _command[2]);
            RegisterSetPieceName(_command[2]);
            Print("saved as " + _command[2]);
        }
        else if (_command[1] == "paste")
        {
            if (_command.Length < 3) return;

            bool setCorners = _command.Length > 3 && _command[3] == "c";
            if (_command[2] != ".")
            {
                _chunk = SetPiece.LoadSetPieceFile(_command[2]);
                Print("loaded" + _command[2]);
            }

            Vector3Int pastePosition = Vector3Int.FloorToInt(Main.Player.transform.position) + new Vector3Int(1, 0, 1);
            SetPiece.Paste(pastePosition, _chunk, setCorners);

            World.UnloadWorld();
            World.LoadWorld();
            Print("pasted");
        }
        else if (_command[1] == "fill")
        {
            FillSelection();
        }

        return;

        Vector3Int SetPosition(Vector3Int pos, Vector3Int offset)
        {
            if (_command.Length < 3)
            {
                pos = Vector3Int.FloorToInt(Main.Player.transform.position) + offset;
            }
            else if (!(!int.TryParse(_command[2], out int x) ||
                       !int.TryParse(_command[3], out int y) ||
                       !int.TryParse(_command[4], out int z))) {
                pos += new Vector3Int(x, y, z);
            } 
            return pos;
        }

        // Parses "set move|move1|move2 <x> <y> <z>" into an offset.
        bool TryParseDelta(out Vector3Int delta)
        {
            delta = Vector3Int.zero;
            if (_command.Length < 5 ||
                !int.TryParse(_command[2], out int x) ||
                !int.TryParse(_command[3], out int y) ||
                !int.TryParse(_command[4], out int z))
            {
                Print($"usage: set {_command[1]} <x> <y> <z>");
                return false;
            }
            delta = new Vector3Int(x, y, z);
            return true;
        }

        // Fills the Pos1..Pos2 box with a block id (numeric, or an ID name).
        void FillSelection()
        {
            if (_command.Length < 3)
            {
                Print("usage: set fill <blockID|ID>");
                return;
            }
            if (SetPiece.Pos1 == Vector3Int.zero || SetPiece.Pos2 == Vector3Int.zero)
            {
                Print("set both corners first (set 1 / set 2)");
                return;
            }

            int blockID;
            if (int.TryParse(_command[2], out int numericID))
                blockID = numericID == -1 ? Block.ConvertID(ID.OverlayBlock) : numericID;
            else if (Enum.TryParse(_command[2], true, out ID stringID) && Block.TryConvertID(stringID, out int convertedID))
                blockID = convertedID;
            else
            {
                Print("unknown block id: " + _command[2]);
                return;
            }

            if (blockID != 0 && Block.GetBlock(blockID) == null)
            {
                Print("unknown block id: " + _command[2]);
                return;
            }

            Vector3Int min = new Vector3Int(
                Mathf.Min(SetPiece.Pos1.x, SetPiece.Pos2.x),
                Mathf.Min(SetPiece.Pos1.y, SetPiece.Pos2.y),
                Mathf.Min(SetPiece.Pos1.z, SetPiece.Pos2.z));
            Vector3Int max = new Vector3Int(
                Mathf.Max(SetPiece.Pos1.x, SetPiece.Pos2.x),
                Mathf.Max(SetPiece.Pos1.y, SetPiece.Pos2.y),
                Mathf.Max(SetPiece.Pos1.z, SetPiece.Pos2.z));

            for (int x = min.x; x <= max.x; x++)
                for (int y = min.y; y <= max.y; y++)
                    for (int z = min.z; z <= max.z; z++)
                        World.SetBlock(new Vector3Int(x, y, z), blockID);

            Print($"filled {min} .. {max} with block {blockID}");
        }
    } 

    private static string _editName;
    private static void EditSetPiece()
    {
        if (_command.Length < 2)
        {
            if (Save.Inst != null)
                Scene.SwitchWorld(GenType.Abyss);
            Print("exited setpiece editor");
            return;
        }

        if (_command[1] == "save")
        {
            if (_editName == null || Save.Inst == null || Save.Inst.current != GenType.Edit)
            {
                Print("nothing to save — enter an editor with 'edit <name>' first");
                return;
            }
            EntityStaticLoad.FlushToChunks();
            Chunk edited = SetPiece.Copy();
            EntityStaticLoad.LoadActiveChunks();
            SetPiece.SaveSetPieceFile(edited, _editName);
            RegisterSetPieceName(_editName);
            Print("saved setpiece: " + _editName);
            return;
        }

        string name = _command[1];
        Chunk setPiece = SetPiece.LoadSetPieceFile(name);
        if (setPiece == null)
        {
            Print("setpiece not found: " + name);
            return;
        }

        // No active game (e.g. main menu) — spin up a standalone editor session.
        bool bootstrap = Save.Inst == null;
        if (bootstrap)
            Save.Set(new Save(GenType.Edit));

        World editWorld = new World(GenType.Edit);
        Gen.GenerateAllFor(editWorld);

        int size = setPiece.size;
        Vector3Int center = new Vector3Int(editWorld.Bounds.x / 2, 1, editWorld.Bounds.z / 2);
        Vector3Int pastePos = new Vector3Int(center.x - size / 2, 1, center.z - size / 2);
        SetPiece.Paste(editWorld, pastePos, setPiece, setCorners: true, authorMode: true);

        Vector3Int spawn = new Vector3Int(center.x, size + 3, center.z);
        editWorld.SpawnPoint = spawn;
        World.Adopt(editWorld);

        _editName = name;
        Main.CreativeMode = true;
        Main.Fly = true;

        if (bootstrap)
        {
            GUIMain.GUIMenu.Show(false);
            _ = new CoroutineTask(Server.StartHost());
        }
        else
        {
            Scene.SwitchWorld(GenType.Edit, spawn);
        }
        Print("editing: " + name );
    }
}
