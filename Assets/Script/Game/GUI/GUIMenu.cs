using System.Collections;
using System.Text;
using UnityEngine;

public partial class GUIMenu
{
    private enum MenuScreen { Main, Host, NewGame, Seed, Pause, Settings, Display, Audio, Gameplay, Keybinds, Keybind, Load, Confirm, Death }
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
    private string _seedInput = "";
    private const int MaxSeedLength = 12;
    private CoroutineTask _scrollTask;
    private string _toast;
    private CoroutineTask _toastTask;
    private bool _dying;
    public bool Showing { get; private set; }

    // New-game setup: chosen before the world is generated.
    private static readonly string[] DelverLabels = { "one", "two", "three" };
    private static readonly MobDifficulty[] EntityOrder =
    {
        MobDifficulty.Peaceful, MobDifficulty.Normal, MobDifficulty.Overwhelming,
    };
    private static readonly WorldDensity[] DensityOrder =
    {
        WorldDensity.Sparse, WorldDensity.Normal, WorldDensity.Lush,
    };
    private static readonly DayLength[] DayLengthOrder =
    {
        DayLength.Short, DayLength.Normal, DayLength.Long,
    };
    private int _delvers = NewGameOptions.Default.Delvers;
    private int _entityIndex = 1;
    private int _densityIndex = 1;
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
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(Server.StartClient()); Show(false); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Main; ShowSettings(); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(Quit()); }
                break;

            case MenuScreen.Host:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); ResetNewGame(); TransitionTo(MenuScreen.NewGame); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Host; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                break;

            case MenuScreen.NewGame:
                if (n == 1) StartNewGame();
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Seed); }
                else if (n >= 3 && n <= 6) { Audio.PlaySFX(SfxID.Text); CycleNewGameSetting(n - 3); }
                break;

            case MenuScreen.Pause:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); _confirmAction = ConfirmAction.Save; _returnScreen = MenuScreen.Pause; TransitionTo(MenuScreen.Confirm); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Pause; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Pause; ShowSettings(); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(QuitToMenu()); }
                break;

            case MenuScreen.Death:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Death; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(QuitToMenu()); }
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
                if (n >= 1 && n <= 2) { Audio.PlaySFX(SfxID.Text); CycleGameplay(n - 1); }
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

    private string BuildText()
    {
        return _screen switch
        {
            MenuScreen.Main => Header("MORIMORI") + "1 > Begin\n2 > Join\n3 > Settings\n4 > Quit Game",
            MenuScreen.Host => Header("Host") + "1 > New\n2 > Load",
            MenuScreen.NewGame => Header("New Game") + RenderNewGame(),
            MenuScreen.Seed => Header("Seed") + RenderSeed(),
            MenuScreen.Pause => Header("Pause") + "1 > Save\n2 > Load\n3 > Settings\n4 > Quit to Menu",
            MenuScreen.Death => Header("Game Over") + "1 > Load\n2 > Main Menu",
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
        bool changed = false;
        foreach (char c in Input.inputString)
        {
            if (c == '\b')
            {
                if (_seedInput.Length > 0)
                {
                    _seedInput = _seedInput.Remove(_seedInput.Length - 1);
                    changed = true;
                }
            }
            else if (c == '\n' || c == '\r' || c == '1')
            {
                Audio.PlaySFX(SfxID.Text);
                TransitionTo(MenuScreen.NewGame);
                return;
            }
            else if (char.IsLetter(c) && _seedInput.Length < MaxSeedLength)
            {
                _seedInput += char.ToLowerInvariant(c);
                changed = true;
            }
        }
        if (changed) RenderNoScroll();
    }

    private string RenderSeed()
    {
        string typed = _seedInput.Length == 0 ? "_" : _seedInput;
        return $"Select Seed: {typed}\n\n1 > Confirm\nBackspace > Erase";
    }

    private void ResetNewGame()
    {
        _seedInput = string.Empty;
        _delvers = NewGameOptions.Default.Delvers;
        _entityIndex = 1;
        _densityIndex = 1;
        _dayLengthIndex = 1;
    }

    /// <summary>Cycles one of the four setup rows (Delvers, Entities, Density, Day Length).</summary>
    private void CycleNewGameSetting(int index)
    {
        switch (index)
        {
            case 0: // delvers: one -> two -> three
                _delvers = _delvers % DelverLabels.Length + 1;
                break;
            case 1: // entities: peaceful -> normal -> overwhelming
                _entityIndex = (_entityIndex + 1) % EntityOrder.Length;
                break;
            case 2: // surface density: sparse -> normal -> lush
                _densityIndex = (_densityIndex + 1) % DensityOrder.Length;
                break;
            case 3: // day length: short -> normal -> long
                _dayLengthIndex = (_dayLengthIndex + 1) % DayLengthOrder.Length;
                break;
        }
        Render();
    }

    private string RenderNewGame() =>
        "1 > Begin\n" +
        "2 > Seed: " + (_seedInput.Length == 0 ? "random" : _seedInput) + "\n" +
        "3 > Delvers: " + DelverLabels[_delvers - 1] + "\n" +
        "4 > Entities: " + EntityOrder[_entityIndex].Label() + "\n" +
        "5 > Density: " + DensityOrder[_densityIndex].Label() + "\n" +
        "6 > Day Length: " + DayLengthOrder[_dayLengthIndex].Label();

    private void StartNewGame()
    {
        Audio.PlaySFX(SfxID.Text);
        _ = new CoroutineTask(LoadingThen(() =>
        {
            ScreenFade.FadeOut(0.3f);
            Save.Inst = new Save(GenType.Abyss, new NewGameOptions
            {
                Seed = _seedInput.Length == 0 ? (int?)null : Gen.HashSeed(_seedInput),
                SeedText = _seedInput,
                Delvers = _delvers,
                Difficulty = EntityOrder[_entityIndex],
                Density = DensityOrder[_densityIndex],
                DayLength = DayLengthOrder[_dayLengthIndex],
            });
            _ = new CoroutineTask(Server.StartHost());
            ResetToNeutral();
        }));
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
            sb.Append($"{i + 1} > Day {save.day}, {Helper.FormatTime(save.time)} ({save.players.Count} players) #{seed}\n");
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
            return $"Load Day {save.day}, {Helper.FormatTime(save.time)}?\n1 > Yes\n2 > No";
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
        Main.SceneMode = SceneMode.Menu;
        // Return players to the pool while still hosting (they aren't tracked by
        // EntityDynamicLoad, so UnloadWorld alone won't despawn them).
        if (Save.Inst != null)
            foreach (PlayerInfo player in Save.Inst.players)
                if (player.Machine != null)
                {
                    ObjectPool.ReturnObject(player.Machine.gameObject);
                    player.Machine = null;
                }
        // Unload the world while still hosting so mobs/entities actually despawn
        // (EntityDynamicLoad.UnloadWorld bails if IsHost() is false).
        World.UnloadWorld();
        Server.StopHost();
        // Reset environment to the bright menu default so the screen isn't black.
        Environment.SetStartEnvironment(EnvironmentType.DayOvercast);
        Environment.Target = EnvironmentType.DayOvercast;
    }
}
