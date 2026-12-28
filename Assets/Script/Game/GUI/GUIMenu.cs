using System.Collections;
using System.Text;
using UnityEngine;

public partial class GUIMenu
{
    private enum MenuScreen { Main, Host, Join, NewGame, Seed, Pause, Settings, Display, Audio, Gameplay, Keybinds, Keybind, Load, Confirm, Death }
    private enum ConfirmAction { None, Save, Load, Keybind }
    private MenuScreen _screen = MenuScreen.Main;
    private int _loadPage;
    private bool _transitioning;
    private ConfirmAction _confirmAction;
    private int _confirmIndex;
    private KeyCode _pendingKeybind;
    private MenuScreen _returnScreen;
    private MenuScreen _loadReturn = MenuScreen.Main;
    private MenuScreen _settingsReturn = MenuScreen.Pause;
    private readonly TextInput _seedInput = new();
    private readonly TextInput _joinHostInput = new();
    private readonly TextInput _joinPortInput = new();
    private int _joinFocus;
    private const int MaxSeedLength = 12;
    private CoroutineTask _scrollTask;
    private string _toast;
    private CoroutineTask _toastTask;
    private bool _dying;
    public bool Showing { get; private set; }

    // Dive loadout: chosen before the world is generated.
    private readonly struct DepthOption
    {
        public readonly string Name;
        public readonly MobDifficulty Difficulty;
        public readonly WorldDensity Density;

        public DepthOption(string name, MobDifficulty difficulty, WorldDensity density)
        {
            Name = name;
            Difficulty = difficulty;
            Density = density;
        }
    }

    private static readonly DepthOption[] Depths =
    {
        new DepthOption("Shallows", MobDifficulty.Normal, WorldDensity.Sparse),
        new DepthOption("Trench", MobDifficulty.Normal, WorldDensity.Normal),
        new DepthOption("Abyssal Deep", MobDifficulty.Overwhelming, WorldDensity.Lush),
    };

    private static readonly DayLength[] DayLengthOrder =
    {
        DayLength.Short, DayLength.Normal, DayLength.Long,
    };
    private int _delvers = NewGameOptions.Default.Delvers;
    private int _depthIndex = 1;
    private int _dayLengthIndex = 1;

    public void Show(bool isShow)
    {
        Showing = isShow;
        if (!isShow) _scrollTask?.Stop();
        if (Main.GUIMenu != null)
            Main.GUIMenu.gameObject.SetActive(isShow);
        if (isShow) Render();
    }

    public void ShowMain()
    {
        Showing = true;
        _transitioning = true;
        _scrollTask?.Stop();
        if (Main.GUIMenu != null)
            Main.GUIMenu.gameObject.SetActive(true);
        _ = new CoroutineTask(LoadingBeforeMain());
    }

    private IEnumerator LoadingBeforeMain()
    {
        yield return PlayLoading(0.75f);
        _transitioning = false;
        _screen = MenuScreen.Main;
        Render();
    }

    public void ShowPause()
    {
        _screen = MenuScreen.Pause;
        Show(true);
    }

    public void ShowDeath()
    {
        if (_dying) return;
        _dying = true;
        Main.GameOver();
        _ = new CoroutineTask(DeathSequence());
    }

    /// <summary>Fades to black, tears the world down, then reveals the Game Over screen
    /// over the empty scene so the death never pops up over the live world.</summary>
    private IEnumerator DeathSequence()
    {
        ScreenFade.FadeOut(0.6f);
        yield return new WaitForSeconds(0.8f);

        TearDownWorld();
        _dying = false;
        _screen = MenuScreen.Death;
        Show(true);
        ScreenFade.FadeIn(1f, 0f);
    }

    /// <summary>Hide the menu and clear any transition so a fresh new/loaded game
    /// starts with no menu on screen. Does NOT switch to the Main screen — the
    /// player is already entering a game.</summary>
    public void ResetToNeutral()
    {
        _transitioning = false;
        Show(false);
    }

    private void ShowSettings()
    {
        _screen = MenuScreen.Settings;
        Render();
    }

    private void ShowKeybinds()
    {
        _screen = MenuScreen.Keybinds;
        RenderNoScroll();
    }

    public void Update()
    {
        if (Main.GUIMenu == null || _transitioning) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Audio.PlaySFX(SfxID.Text);
            if (Showing && _screen == MenuScreen.Death) return; // death menu can't be dismissed
            if (Showing) Back();
            else ShowPause();
            return;
        }

        if (!Showing) return;

        if (_screen == MenuScreen.Seed)
        {
            HandleSeedInput();
            return;
        }

        if (_screen == MenuScreen.Join)
        {
            HandleJoinInput();
            return;
        }

        if (_screen == MenuScreen.Keybind)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Audio.PlaySFX(SfxID.Text); _rebinding = false; ShowKeybinds(); return; }
            if (TryGetPressedKey(out KeyCode key))
            {
                Audio.PlaySFX(SfxID.Text);
                _pendingKeybind = key;
                string conflict = FindKeybindConflict(key);
                if (conflict != null)
                {
                    _confirmAction = ConfirmAction.Keybind;
                    _returnScreen = MenuScreen.Keybind;
                    TransitionTo(MenuScreen.Confirm);
                }
                else
                {
                    ApplyKeybind(key);
                    _rebinding = false;
                    ShowKeybinds();
                }
            }
            return;
        }
        else if (_screen == MenuScreen.Keybinds && _rebinding)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Audio.PlaySFX(SfxID.Text); _rebinding = false; Render(); return; }
            if (TryGetPressedKey(out KeyCode key))
            {
                Audio.PlaySFX(SfxID.Text);
                ApplyKeybind(key);
                _rebinding = false;
                Render();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) Select(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) Select(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) Select(3);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) Select(4);
        else if (Input.GetKeyDown(KeyCode.Alpha5)) Select(5);
        else if (Input.GetKeyDown(KeyCode.Alpha6)) Select(6);
        else if (Input.GetKeyDown(KeyCode.Alpha7)) Select(7);
        else if (Input.GetKeyDown(KeyCode.Alpha8)) Select(8);
        else if (Input.GetKeyDown(KeyCode.Alpha9)) Select(9);
        else if (Input.GetKeyDown(KeyCode.Alpha0)) Select(0);
    }

    private void Back()
    {
        switch (_screen)
        {
            case MenuScreen.Host:
                TransitionTo(MenuScreen.Main);
                break;
            case MenuScreen.Join:
                TransitionTo(MenuScreen.Main);
                break;
            case MenuScreen.NewGame:
                TransitionTo(MenuScreen.Host);
                break;
            case MenuScreen.Seed:
                TransitionTo(MenuScreen.NewGame);
                break;
            case MenuScreen.Load:
                TransitionTo(_loadReturn);
                break;
            case MenuScreen.Pause:
                Show(false);
                break;
            case MenuScreen.Death:
                Show(false);
                break;
            case MenuScreen.Settings:
                TransitionTo(_settingsReturn);
                break;
            case MenuScreen.Display:
            case MenuScreen.Audio:
            case MenuScreen.Gameplay:
            case MenuScreen.Keybinds:
                TransitionTo(MenuScreen.Settings);
                break;
            case MenuScreen.Keybind:
                _rebinding = false;
                ShowKeybinds();
                break;
            case MenuScreen.Confirm:
                TransitionTo(_returnScreen);
                break;
        }
    }

    private void Select(int n)
    {
        switch (_screen)
        {
            case MenuScreen.Main:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Host); }
                else if (n == 2)
                {
                    Audio.PlaySFX(SfxID.Text);
                    Server.TryParseAddress(Settings.Inst.LastJoinAddress ?? "", out string host, out ushort port);
                    _joinHostInput.Set(host);
                    _joinPortInput.Set(port.ToString());
                    _joinFocus = 0;
                    TransitionTo(MenuScreen.Join);
                }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Main; ShowSettings(); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(Quit()); }
                break;

            case MenuScreen.Host:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); ResetNewGame(); TransitionTo(MenuScreen.NewGame); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Host; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                break;

            case MenuScreen.NewGame:
                if (n == 1) StartNewGame();
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Seed); }
                else if (n >= 3 && n <= 8) { Audio.PlaySFX(SfxID.Text); CycleNewGameSetting(n - 3); }
                break;

            case MenuScreen.Pause:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); _confirmAction = ConfirmAction.Save; _returnScreen = MenuScreen.Pause; TransitionTo(MenuScreen.Confirm); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Pause; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Pause; ShowSettings(); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(QuitToMenu()); }
                else if (n == 5 && Mirror.NetworkServer.active) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                break;

            case MenuScreen.Death:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); ResetNewGame(); TransitionTo(MenuScreen.NewGame); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Death; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(QuitToMenu()); }
                break;

            case MenuScreen.Settings:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Display); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Audio); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Gameplay); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Keybinds); }
                break;

            case MenuScreen.Display:
                if (n >= 1 && n <= 5) { Audio.PlaySFX(SfxID.Text); CycleDisplay(n - 1); }
                break;

            case MenuScreen.Audio:
                if (n >= 1 && n <= 3) { Audio.PlaySFX(SfxID.Text); CycleAudio(n - 1); }
                break;

            case MenuScreen.Gameplay:
                if (n >= 1 && n <= 5) { Audio.PlaySFX(SfxID.Text); CycleGameplay(n - 1); }
                break;

            case MenuScreen.Keybinds:
                HandleKeybindSelect(n);
                break;

            case MenuScreen.Load:
                if (n >= 1 && n <= 8)
                {
                    int index = _loadPage * 8 + (n - 1);
                    if (index < Saves.Inst.List.Count)
                    {
                        Audio.PlaySFX(SfxID.Text);
                        _confirmAction = ConfirmAction.Load;
                        _confirmIndex = index;
                        _returnScreen = MenuScreen.Load;
                        TransitionTo(MenuScreen.Confirm);
                    }
                }
                break;

            case MenuScreen.Confirm:
                if (n == 1) ConfirmExecute();
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(_returnScreen); }
                break;
        }
    }

    private void ConfirmExecute()
    {
        Audio.PlaySFX(SfxID.Text);
        if (_confirmAction == ConfirmAction.Save)
        {
            _ = new CoroutineTask(LoadingThen(() => { Saves.SaveGame(); _screen = MenuScreen.Pause; ShowToast("Game saved!"); }));
        }
        else if (_confirmAction == ConfirmAction.Load)
        {
            _ = new CoroutineTask(LoadingThen(() =>
            {
                ScreenFade.FadeOut(0.3f);
                Saves.LoadSave(Saves.Inst.List[_confirmIndex]);
                _ = new CoroutineTask(Server.StartHost());
                ResetToNeutral();
            }));
        }
        else if (_confirmAction == ConfirmAction.Keybind)
        {
            ApplyKeybind(_pendingKeybind);
            _rebinding = false;
            ShowKeybinds();
        }
    }

    private void Render()
    {
        Main.GUIMenu.text = BuildText() + (HasBack() ? "\n\nESC > Back" : "") + (_toast != null ? "\n\n" + _toast : "");
        _scrollTask?.Stop();
        float mult = Settings.ScrollSpeeds[Settings.Inst.ScrollSpeedIndex];
        int speed = Mathf.RoundToInt(1150 * mult);
        _scrollTask = TextScroller.HandleScroll(Main.GUIMenu, speed: speed);
    }

    private void RenderNoScroll()
    {
        _scrollTask?.Stop();
        Main.GUIMenu.text = BuildText() + (HasBack() ? "\n\nESC > Back" : "") + (_toast != null ? "\n\n" + _toast : "");
    }

    private bool HasBack()
    {
        return _screen switch
        {
            MenuScreen.Main => false,
            MenuScreen.Death => false,
            _ => true,
        };
    }

    private string RenderDeath()
    {
        string result = Dive.Resolved
            ? Dive.LastVictory
                ? $"The bell surfaces with the haul: {Trade.Format(Dive.LastDeposited)}.\nBanked for the next dive.\n\n"
                : $"Quota missed ({Trade.Format(Dive.LastDeposited)} / {Trade.Format(Dive.LastQuota)}).\nThe dive party is lost.\n" +
                  (Dive.LastDeposited > 0 ? $"The bell still banks {Trade.Format(Dive.LastDeposited)}.\n\n" : "\n")
            : "";
        return result + "1 > Next Dive\n2 > Load\n3 > Main Menu";
    }

    private string BuildText()
    {
        return _screen switch
        {
            MenuScreen.Main => Header("MORIMORI") + "1 > Begin\n2 > Join\n3 > Settings\n4 > Quit Game",
            MenuScreen.Host => Header("Host") + "1 > New\n2 > Load\n\nIP: " + Server.HostEndpoint() + "\n3 > Copy IP Address",
            MenuScreen.Join => Header("Join") + RenderJoin(),
            MenuScreen.NewGame => Header("Loadout") + RenderNewGame(),
            MenuScreen.Seed => Header("Seed") + RenderSeed(),
            MenuScreen.Pause => Header("Pause") + "1 > Save\n2 > Load\n3 > Settings\n4 > Quit to Menu" + (Mirror.NetworkServer.active ? "\n\nIP: " + Server.HostEndpoint() + "\n5 > Copy IP Address" : ""),
            MenuScreen.Death => Header(Dive.Resolved && Dive.LastVictory ? "Dive Complete" : "Game Over") + RenderDeath(),
            MenuScreen.Settings => Header("Settings") + RenderSettings(),
            MenuScreen.Display => Header("Display") + RenderDisplay(),
            MenuScreen.Audio => Header("Audio") + RenderAudio(),
            MenuScreen.Gameplay => Header("Gameplay") + RenderGameplay(),
            MenuScreen.Keybinds => Header("Keybinds") + RenderKeybinds(),
            MenuScreen.Keybind => Header(KeybindList[_keybindIndex].Label) + RenderKeybind(),
            MenuScreen.Load => Header("Load") + RenderLoad(),
            MenuScreen.Confirm => Header("Confirm") + RenderConfirm(),
            _ => ""
        };
    }

    private static string Header(string name) => $"+-= =.·:·. {name} .·:·.= =-+\n";

    private void ShowToast(string message)
    {
        _toastTask?.Stop();
        _toast = message;
        _toastTask = new CoroutineTask(ClearToast());
        RenderNoScroll();
    }

    private IEnumerator ClearToast()
    {
        yield return new WaitForSeconds(1.5f);
        _toast = null;
        _toastTask = null;
        if (Showing) RenderNoScroll();
    }

    private void TransitionTo(MenuScreen target)
    {
        if (_transitioning) return;
        _transitioning = true;
        _scrollTask?.Stop();
        _ = new CoroutineTask(PlayLoading(0.3f, () =>
        {
            _screen = target;
            _transitioning = false;
            Render();
        }));
    }

    private const float LoadingFrameRate = 0.06f; // fixed animation speed

    private IEnumerator LoadingThen(System.Action done)
    {
        _transitioning = true;
        yield return PlayLoading(0.45f);
        _transitioning = false;
        done();
    }

    /// <summary>Plays the loading animation for a fixed duration at a constant
    /// frame rate, then invokes <paramref name="done"/> (if provided).</summary>
    private IEnumerator PlayLoading(float duration, System.Action done = null)
    {
        _scrollTask?.Stop(); // stop any stale scroll so old menu text isn't appended over the loading dots
        string[] frames = { ".", ". ·", ". · .", ". · . ·", ". · . · ." };
        int i = 0;
        float end = Time.time + duration;
        while (Time.time < end)
        {
            Main.GUIMenu.text = frames[i % frames.Length];
            i++;
            yield return new WaitForSeconds(LoadingFrameRate);
        }
        done?.Invoke();
    }
    /// <summary>Types letters into the seed field (Backspace erases); 1 (or Enter) confirms
    /// the seed and returns to the setup screen, an empty field means a random seed.</summary>
    private void HandleSeedInput()
    {
        InputResult result = _seedInput.Update(char.IsLetter, MaxSeedLength);
        if (result == InputResult.Submitted || Input.GetKeyDown(KeyCode.Alpha1))
        {
            Audio.PlaySFX(SfxID.Text);
            TransitionTo(MenuScreen.NewGame);
            return;
        }
        if (result == InputResult.Changed) RenderNoScroll();
    }

    private string RenderSeed()
    {
        return $"Select Seed: {_seedInput.Render('|')}\n\n1 > Confirm\nArrows > Move cursor\nBackspace > Erase";
    }

    private void HandleJoinInput()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            Audio.PlaySFX(SfxID.Text);
            _joinFocus = 1 - _joinFocus;
            RenderNoScroll();
            return;
        }

        InputResult result = _joinFocus == 0
            ? _joinHostInput.Update(c => char.IsLetterOrDigit(c) || c == '.' || c == '-', 64)
            : _joinPortInput.Update(char.IsDigit, 5);

        if (result == InputResult.Submitted)
        {
            string address = _joinHostInput.Text + ":" + _joinPortInput.Text;
            if (!Server.TryParseAddress(address, out _, out _))
            {
                ShowToast("Invalid address");
                return;
            }
            Audio.PlaySFX(SfxID.Text);
            Settings.Inst.LastJoinAddress = address;
            Settings.Save();
            _ = new CoroutineTask(Server.StartClient(address));
            Show(false);
            return;
        }
        if (result == InputResult.Changed) RenderNoScroll();
    }

    private void CopyHostAddress()
    {
        string ip = Server.HostIp();
        GUIUtility.systemCopyBuffer = ip;
        ShowToast($"Copied '{ip}' to your clipboard");
    }

    private string RenderJoin()
    {
        string ipLine = (_joinFocus == 0 ? "> " : "  ") + "IP: " + _joinHostInput.Render(_joinFocus == 0 ? '|' : '\0');
        string portLine = (_joinFocus == 1 ? "> " : "  ") + "Port: " + _joinPortInput.Render(_joinFocus == 1 ? '|' : '\0');
        return ipLine + "\n" + portLine + "\n\nTab > Switch\nEnter > Join\nArrows > Move cursor\nBackspace > Erase";
    }

    private void ResetNewGame()
    {
        _seedInput.Set("");
        _delvers = Mathf.Min(NewGameOptions.Default.Delvers, DiveMeta.MaxDelvers);
        _depthIndex = 1;
        _dayLengthIndex = 1;
    }

    /// <summary>Cycles the loadout rows (Delvers, Depth, Day Length) or buys an upgrade.</summary>
    private void CycleNewGameSetting(int index)
    {
        switch (index)
        {
            case 0: // delvers: cycle 1..MaxDelvers
                _delvers = _delvers % DiveMeta.MaxDelvers + 1;
                break;
            case 1: // depth: shallows -> trench -> abyssal deep
                _depthIndex = (_depthIndex + 1) % Depths.Length;
                break;
            case 2: // day length: short -> normal -> long
                _dayLengthIndex = (_dayLengthIndex + 1) % DayLengthOrder.Length;
                break;
            case 3: // larger party
                DiveMeta.Inst.TryBuyParty();
                _delvers = Mathf.Min(_delvers, DiveMeta.MaxDelvers);
                break;
            case 4: // bell armor
                DiveMeta.Inst.TryBuyBellArmor();
                break;
            case 5: // deeper dive
                DiveMeta.Inst.TryBuyHardDive();
                break;
        }
        Render();
    }

    private string RenderNewGame() =>
        "1 > Begin\n" +
        "2 > Seed: " + (_seedInput.Text.Length == 0 ? "random" : _seedInput.Text) + "\n" +
        "3 > Delvers: " + _delvers + " / " + DiveMeta.MaxDelvers + "\n" +
        "4 > Depth: " + Depths[_depthIndex].Name + " (" + Depths[_depthIndex].Difficulty + ", " + Depths[_depthIndex].Density + ")\n" +
        "5 > Day Length: " + DayLengthOrder[_dayLengthIndex].Label() + "\n" +
        "6 > Larger party (" + DiveMeta.Inst.PartyBonus + "/" + DiveMeta.MaxPartyBonus + "): " +
            UpgradeCost(DiveMeta.Inst.PartyBonus >= DiveMeta.MaxPartyBonus, DiveMeta.Inst.PartyCost) + "\n" +
        "7 > Bell armor (" + DiveMeta.Inst.BellArmor + "/" + DiveMeta.MaxBellArmor + "): " +
            UpgradeCost(DiveMeta.Inst.BellArmor >= DiveMeta.MaxBellArmor, DiveMeta.Inst.BellArmorCost) + "\n" +
        "8 > Deeper dive (" + DiveMeta.Inst.HardDive + "/" + DiveMeta.MaxHardDive + "): " +
            UpgradeCost(DiveMeta.Inst.HardDive >= DiveMeta.MaxHardDive, DiveMeta.Inst.HardDiveCost) + "\n" +
        "\nBanked: " + Trade.Format(DiveMeta.Inst.Money);

    private static string UpgradeCost(bool maxed, int cost) =>
        maxed ? "MAX" : Trade.Colored(Trade.Format(cost), DiveMeta.Inst.Money >= cost);

    private void StartNewGame()
    {
        Audio.PlaySFX(SfxID.Text);
        _ = new CoroutineTask(LoadingThen(() =>
        {
            ScreenFade.FadeOut(0.3f);
            BeginNewGame();
        }));
    }

    public void AutoStartNewGame()
    {
        ResetNewGame();
        ScreenFade.FadeOut(0.3f);
        BeginNewGame();
        ResetToNeutral();
    }

    private void BeginNewGame()
    {
        DepthOption depth = Depths[_depthIndex];
        Save.Set(new Save(GenType.Abyss, new NewGameOptions
        {
            Seed = _seedInput.Text.Length == 0 ? (int?)null : Gen.HashSeed(_seedInput.Text),
            SeedText = _seedInput.Text,
            Delvers = _delvers,
            Difficulty = depth.Difficulty,
            Density = depth.Density,
            DayLength = DayLengthOrder[_dayLengthIndex],
        }));
        Save.Inst.enemyTierOffset = DiveMeta.Inst.HardDive;
        _ = new CoroutineTask(Server.StartHost());
    }

    private string RenderLoad()
    {
        if (Saves.Inst.List.Count == 0)
            return "No saves found";
        var sb = new StringBuilder();
        int start = _loadPage * 8;
        for (int i = 0; i < 8; i++)
        {
            int index = start + i;
            if (index >= Saves.Inst.List.Count) break;
            Save save = Saves.Inst.List[index];
            string seed = string.IsNullOrEmpty(save.seedText) ? save.seed.ToString() : save.seedText;
            sb.Append($"{i + 1} > Day {save.day} ({save.PlayerCount} players) #{seed}\n");
        }
        return sb.ToString();
    }

    private string RenderConfirm()
    {
        if (_confirmAction == ConfirmAction.Save)
            return "Save the game?\n1 > Yes\n2 > No";
        if (_confirmAction == ConfirmAction.Load)
        {
            Save save = Saves.Inst.List[_confirmIndex];
            return $"Load Day {save.day}?\n1 > Yes\n2 > No";
        }
        if (_confirmAction == ConfirmAction.Keybind)
        {
            var (label, _) = KeybindList[_keybindIndex];
            string conflict = FindKeybindConflict(_pendingKeybind);
            return $"\"{_pendingKeybind}\" is already bound to {conflict}.\nOverwrite {label}? \n1 > Yes\n2 > No";
        }
        return "";
    }

    private static IEnumerator Quit()
    {
        ScreenFade.FadeOut(0.5f);
        yield return new WaitForSeconds(0.6f);
        Application.Quit();
    }

    private IEnumerator QuitToMenu()
    {
        if (Settings.Inst.AutoSaveIndex == 1 && Save.Inst != null) Saves.SaveGameNow();
        ScreenFade.FadeOut(0.5f);
        yield return new WaitForSeconds(0.6f);
        TearDownWorld();
        ShowMain();
        ScreenFade.FadeIn(1f, 0f);
    }

    /// <summary>Stops game mode, returns players to the pool, unloads the world and stops
    /// hosting. Callers fade to black first.</summary>
    private static void TearDownWorld()
    {
        GUIMain.OnGameEnd();
        Main.LeaveGame();
        Session.End();
        Server.StopHost();
        Environment.Snap(EnvironmentType.DayOvercast);
    }
}
