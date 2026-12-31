using System.Collections;
using System.Text;
using UnityEngine;

public partial class GUIMenu
{
    private enum MenuScreen { Main, Host, Join, Hub, Moon, MoonDetail, Upgrades, Pause, Settings, Display, Audio, Gameplay, Keybinds, Keybind, Load, Confirm, Death }
    private enum ConfirmAction { None, Save, Load, Keybind, Moon, Land, BellArmor, Ship, NoFunds, Locked, NewGame }
    private MenuScreen _screen = MenuScreen.Main;
    private int _loadPage;
    private bool _transitioning;
    private ConfirmAction _confirmAction;
    private int _confirmIndex;
    private string _confirmMessage;
    private KeyCode _pendingKeybind;
    private MenuScreen _returnScreen;
    private MenuScreen _loadReturn = MenuScreen.Main;
    private MenuScreen _settingsReturn = MenuScreen.Pause;
    private readonly TextInput _joinHostInput = new();
    private readonly TextInput _joinPortInput = new();
    private int _joinFocus;
    private CoroutineTask _scrollTask;
    private string _toast;
    private CoroutineTask _toastTask;
    private bool _dying;
    public bool Showing { get; private set; }

    public bool TerminalShowing => Showing && IsTerminalScreen;

    private bool IsTerminalScreen =>
        _screen == MenuScreen.Hub ||
        _screen == MenuScreen.Moon ||
        _screen == MenuScreen.MoonDetail ||
        _screen == MenuScreen.Upgrades ||
        (_screen == MenuScreen.Confirm && (_returnScreen == MenuScreen.Hub || _returnScreen == MenuScreen.Moon || _returnScreen == MenuScreen.MoonDetail || _returnScreen == MenuScreen.Upgrades));

    private int _moonIndex;
    private int _signalVersion = -1;
    private int _moonDetailIndex;

    public void Show(bool isShow)
    {
        Showing = isShow;
        if (!isShow)
        {
            _scrollTask?.Stop();
            BellSignal.Cancel();
        }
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

    public void OpenTerminal()
    {
        _screen = MenuScreen.Hub;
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

        if (_screen == MenuScreen.Hub && BellSignal.Version != _signalVersion) RenderLive();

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
                TransitionTo(MenuScreen.Host);
                break;
            case MenuScreen.Hub:
                Show(false);
                break;
            case MenuScreen.Moon:
            case MenuScreen.Upgrades:
                TransitionTo(MenuScreen.Hub);
                break;
            case MenuScreen.MoonDetail:
                TransitionTo(MenuScreen.Moon);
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
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Main; ShowSettings(); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(Quit()); }
                break;

            case MenuScreen.Host:
                if (HasExistingRun)
                {
                    if (n == 1) { Audio.PlaySFX(SfxID.Text); ContinueLatestSave(); }
                    else if (n == 2) { Audio.PlaySFX(SfxID.Text); _confirmAction = ConfirmAction.NewGame; _returnScreen = MenuScreen.Host; TransitionTo(MenuScreen.Confirm); }
                    else if (n == 3) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Host; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                    else if (n == 4) { Audio.PlaySFX(SfxID.Text); OpenJoin(); }
                    else if (n == 5) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                }
                else
                {
                    if (n == 1) { Audio.PlaySFX(SfxID.Text); _moonIndex = 0; BeginNewGame(); }
                    else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Host; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                    else if (n == 3) { Audio.PlaySFX(SfxID.Text); OpenJoin(); }
                    else if (n == 4) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                }
                break;

            case MenuScreen.Hub:
                if (World.IsHub) SelectHubTerminal(n);
                else SelectDiveTerminal(n);
                break;

            case MenuScreen.Moon:
                if (n >= 1 && n <= Moons.All.Length)
                {
                    Audio.PlaySFX(SfxID.Text);
                    _moonDetailIndex = n - 1;
                    TransitionTo(MenuScreen.MoonDetail);
                }
                break;

            case MenuScreen.MoonDetail:
                if (n == 1) PickMoon(_moonDetailIndex);
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Moon); }
                break;

            case MenuScreen.Upgrades:
                if (n == 1) ConfirmUpgrade(ConfirmAction.BellArmor, "Bell armor", Save.Inst.BellArmor, Save.MaxBellArmor, Save.Inst.BellArmorCost);
                else if (n == 2) ConfirmUpgrade(ConfirmAction.Ship, $"Ship {Ship.Side}x{Ship.Side}", Save.Inst.ShipLevel, Ship.MaxLevel, Save.Inst.ShipCost);
                break;

            case MenuScreen.Pause:
                if (n == 1)
                {
                    if (!World.IsHub) { ShowToast("Can't save during a dive."); break; }
                    Audio.PlaySFX(SfxID.Text); _confirmAction = ConfirmAction.Save; _returnScreen = MenuScreen.Pause; TransitionTo(MenuScreen.Confirm);
                }
                else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Pause; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                else if (n == 3) { Audio.PlaySFX(SfxID.Text); _settingsReturn = MenuScreen.Pause; ShowSettings(); }
                else if (n == 4) { Audio.PlaySFX(SfxID.Text); _ = new CoroutineTask(QuitToMenu()); }
                else if (n == 5 && Mirror.NetworkServer.active) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                break;

            case MenuScreen.Death:
                if (n == 1) { Audio.PlaySFX(SfxID.Text); _moonIndex = 0; BeginNewGame(); }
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
            LoadGameAt(_confirmIndex);
        }
        else if (_confirmAction == ConfirmAction.Keybind)
        {
            ApplyKeybind(_pendingKeybind);
            _rebinding = false;
            ShowKeybinds();
        }
        else if (_confirmAction == ConfirmAction.Moon)
        {
            _moonIndex = _confirmIndex;
            TransitionTo(MenuScreen.Hub);
        }
        else if (_confirmAction == ConfirmAction.Land)
        {
            StartDive();
        }
        else if (_confirmAction == ConfirmAction.NewGame)
        {
            _moonIndex = 0;
            BeginNewGame();
        }
        else if (_confirmAction == ConfirmAction.NoFunds || _confirmAction == ConfirmAction.Locked)
        {
            TransitionTo(_returnScreen);
        }
        else if (_confirmAction == ConfirmAction.BellArmor || _confirmAction == ConfirmAction.Ship)
        {
            bool bought = _confirmAction == ConfirmAction.BellArmor
                ? Save.Inst.TryBuyBellArmor()
                : Save.Inst.TryBuyShip();
            if (bought)
            {
                Saves.SaveGameNow();
                Ship.RebuildHub();
            }
            _screen = _returnScreen;
            Render();
        }
    }

    private void Render()
    {
        _scrollTask?.Stop();
        RenderLive();
        float mult = Settings.ScrollSpeeds[Settings.Inst.ScrollSpeedIndex];
        int speed = Mathf.RoundToInt(1150 * mult);
        _scrollTask = TextScroller.HandleScroll(Main.GUIMenu, speed: speed);
    }

    private void RenderNoScroll()
    {
        _scrollTask?.Stop();
        RenderLive();
    }

    private void RenderLive()
    {
        _signalVersion = BellSignal.Version;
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
        string result;
        if (!Dive.Resolved) result = "";
        else if (Dive.QuotaMissed)
            result = "The quota went unmet. The company is done with you.\n\n";
        else if (Dive.LastExtracted)
            result = $"The bell surfaces with {Trade.Format(Dive.LastCargo)}.\nBanked.\n\n";
        else
            result = "The dive party is lost.\n" +
                     (Dive.LastCargo > 0 ? $"Lost {Trade.Format(Dive.LastCargo)} in cargo.\n\n" : "\n");
        return result + "1 > Next Dive\n2 > Load\n3 > Main Menu";
    }

    private string BuildText()
    {
        return _screen switch
        {
            MenuScreen.Main => Header("MORIMORI") + "1 > Begin\n2 > Settings\n3 > Quit Game",
            MenuScreen.Host => Header("Host") + RenderHost(),
            MenuScreen.Join => Header("Join") + RenderJoin(),
            MenuScreen.Hub => Header("Terminal") + BellSignal.Text() + "\n\n" + RenderTerminal(),
            MenuScreen.Moon => Header("Moons") + RenderMoons(),
            MenuScreen.MoonDetail => Header(Moons.All[_moonDetailIndex].Name) + RenderMoonDetail(),
            MenuScreen.Upgrades => Header("Upgrades") + RenderUpgrades(),
            MenuScreen.Pause => Header("Pause") + "1 > Save\n2 > Load\n3 > Settings\n4 > Quit to Menu" + (Mirror.NetworkServer.active ? "\n\nIP: " + Server.HostEndpoint() + "\n5 > Copy IP Address" : ""),
            MenuScreen.Death => Header(Dive.Resolved && Dive.LastExtracted ? "Dive Complete" : "Game Over") + RenderDeath(),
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

    private void ConfirmUpgrade(ConfirmAction action, string label, int level, int max, int cost)
    {
        if (level >= max) return;
        if (!Save.Inst.CanAfford(cost)) { ShowNoFunds(label, cost); return; }
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = action;
        _returnScreen = _screen;
        TransitionTo(MenuScreen.Confirm);
    }

    private void UpgradeDetails(out string label, out int next, out int max, out int cost)
    {
        bool bell = _confirmAction == ConfirmAction.BellArmor;
        label = bell ? "Bell armor" : $"Ship {Ship.Side}x{Ship.Side}";
        next = (bell ? Save.Inst.BellArmor : Save.Inst.ShipLevel) + 1;
        max = bell ? Save.MaxBellArmor : Ship.MaxLevel;
        cost = bell ? Save.Inst.BellArmorCost : Save.Inst.ShipCost;
    }

    private void ShowNoFunds(string label, int cost)
    {
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = ConfirmAction.NoFunds;
        _confirmMessage = $"You do not have the funds for {label} ({Trade.Format(cost)}).";
        _returnScreen = _screen;
        TransitionTo(MenuScreen.Confirm);
    }

    private string RenderHost()
    {
        string options = HasExistingRun
            ? "1 > Continue\n2 > New Game\n3 > Load\n4 > Join"
            : "1 > New\n2 > Load\n3 > Join";
        string copy = HasExistingRun ? "5 > Copy IP Address" : "4 > Copy IP Address";
        return options + "\n\nIP: " + Server.HostEndpoint() + "\n" + copy;
    }

    private string RenderTerminal() => World.IsHub ? RenderHubTerminal() : RenderDiveTerminal();

    private string RenderHubTerminal()
    {
        string extract = !CollectionBell.HasBell
            ? "4 > Ping · Call Deposit Bell\n"
            : Dive.Cargo > 0
                ? $"4 > Ping · Extract {Trade.Format(Dive.ExtractValue)} ({Dive.ExtractionFeeName} {Dive.ExtractionFeePercent}%)\n"
                : "4 > Ping · Extract (bell empty)\n";
        Moon moon = Moons.All[_moonIndex];
        string locked = Save.Inst.IsUnlocked(moon) ? "" : " (locked)";
        return "1 > Ping · Land\n" +
               "2 > Moon: " + moon.Name + locked + "\n" +
               "3 > Upgrades\n" +
               extract;
    }

    private string RenderDiveTerminal()
    {
        if (!CollectionBell.HasBell)
            return "1 > Ping · Call Extraction Bell\n2 > Ping · Surface\n";

        string hold = $"Extraction bell out · {Trade.Format(Dive.Cargo)} in its hold";
        float countdown = CollectionBell.Countdown;
        if (countdown > 0f) hold += $" · {Mathf.CeilToInt(countdown)}s";
        return hold + "\n1 > Ping · Surface\n";
    }

    private void SelectHubTerminal(int n)
    {
        if (n == 1) PingLanding();
        else if (n == 2) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Moon); }
        else if (n == 3) { Audio.PlaySFX(SfxID.Text); TransitionTo(MenuScreen.Upgrades); }
        else if (n == 4) PingHubBell();
    }

    private void SelectDiveTerminal(int n)
    {
        if (CollectionBell.HasBell)
        {
            if (n == 1) PingSurface();
            return;
        }
        if (n == 1) PingExtractionBell();
        else if (n == 2) PingSurface();
    }

    private void PingLanding()
    {
        Moon moon = Moons.All[_moonIndex];
        if (!Save.Inst.IsUnlocked(moon)) { ShowLocked(moon); return; }
        if (!Save.Inst.CanAfford(moon.Cost)) { ShowNoFunds(moon.Name, moon.Cost); return; }
        Audio.PlaySFX(SfxID.Text);
        int index = _moonIndex;
        BellSignal.Send($"land · {moon.Name}", () => ConfirmLanding(index));
    }

    private void PingHubBell()
    {
        Audio.PlaySFX(SfxID.Text);
        if (!CollectionBell.HasBell)
        {
            BellSignal.Send("call deposit bell", () =>
            {
                CollectionBell.CallExtract();
                ShowToast("Deposit bell called.");
            });
            return;
        }
        if (Dive.Cargo <= 0)
        {
            ShowToast("The bell is empty.");
            return;
        }
        BellSignal.Send($"extract {Trade.Format(Dive.ExtractValue)}", ExtractBell);
    }

    private void PingExtractionBell()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("call extraction bell", () =>
        {
            CollectionBell.CallExtract();
            ShowToast("Extraction bell called.");
        });
    }

    private void PingSurface()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("surface", () =>
        {
            Show(false);
            Dive.Leave();
        });
    }

    private void ExtractBell()
    {
        Audio.PlaySFX(SfxID.Text);
        if (Dive.Cargo <= 0)
        {
            ShowToast("The bell is empty.");
            return;
        }
        int payout = Dive.Extract();
        Saves.SaveGameNow();
        ShowToast($"Extracted {Trade.Format(payout)} ({Dive.ExtractionFeeName} {Dive.ExtractionFeePercent}%).");
    }

    private string RenderUpgrades() =>
        UpgradeRow(1, "Bell armor", Save.Inst.BellArmor, Save.MaxBellArmor, Save.Inst.BellArmorCost) +
        UpgradeRow(2, $"Ship {Ship.Side}x{Ship.Side}", Save.Inst.ShipLevel, Ship.MaxLevel, Save.Inst.ShipCost);

    private static string UpgradeRow(int number, string label, int level, int max, int cost) =>
        $"{number} > {label} ({level}/{max}): {UpgradeCost(level >= max, cost)}\n";

    private string RenderMoons()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Moons.All.Length; i++)
        {
            Moon moon = Moons.All[i];
            string cost = moon.Cost == 0 ? "free" : Trade.Format(moon.Cost);
            string locked = Save.Inst.IsUnlocked(moon) ? "" : " · locked";
            sb.Append($"{i + 1} > {(i == _moonIndex ? "* " : "")}{moon.Name} · {Trade.Colored(cost, Save.Inst.CanAfford(moon.Cost))} · {moon.Difficulty} · loot {moon.Loot.Label()}{locked}\n");
        }
        return sb.ToString();
    }

    private string RenderMoonDetail()
    {
        Moon moon = Moons.All[_moonDetailIndex];
        bool unlocked = Save.Inst.IsUnlocked(moon);
        var sb = new StringBuilder();
        sb.Append(moon.Flavor).Append("\n\n");
        sb.Append($"Difficulty: {moon.Difficulty}\n");
        sb.Append($"Loot: {moon.Loot.Label()}\n");
        var weather = new StringBuilder();
        foreach (WeatherPhenomena w in moon.Weathers)
        {
            if (weather.Length > 0) weather.Append(" / ");
            weather.Append(w == WeatherPhenomena.None ? "Clear" : w.ToString());
        }
        sb.Append($"Weather: {weather}\n");
        var enemies = new StringBuilder();
        foreach ((ID id, _) in MoonEnemyPool.For(moon))
        {
            if (enemies.Length > 0) enemies.Append(", ");
            enemies.Append(Helper.ToDisplayName(id));
        }
        sb.Append($"Enemies: {enemies}\n");
        sb.Append($"Travel: {(moon.Cost == 0 ? "free" : Trade.Format(moon.Cost))}\n");
        if (!unlocked) sb.Append($"\nLocked — {MoonUnlocks.HintFor(moon.Unlock)}\n");
        sb.Append('\n');
        if (unlocked) sb.Append("1 > Travel\n");
        sb.Append("2 > Back");
        return sb.ToString();
    }

    private void PickMoon(int index)
    {
        Moon moon = Moons.All[index];
        if (!Save.Inst.IsUnlocked(moon))
        {
            ShowLocked(moon);
            return;
        }
        if (!Save.Inst.CanAfford(moon.Cost))
        {
            ShowNoFunds(moon.Name, moon.Cost);
            return;
        }
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = ConfirmAction.Moon;
        _confirmIndex = index;
        _returnScreen = MenuScreen.MoonDetail;
        TransitionTo(MenuScreen.Confirm);
    }

    private void ShowLocked(Moon moon)
    {
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = ConfirmAction.Locked;
        _confirmMessage = $"{moon.Name} is out of reach — {MoonUnlocks.HintFor(moon.Unlock)}";
        _returnScreen = _screen;
        TransitionTo(MenuScreen.Confirm);
    }

    private static string UpgradeCost(bool maxed, int cost) =>
        maxed ? "MAX" : Trade.Colored(Trade.Format(cost), Save.Inst.CanAfford(cost));

    private void ConfirmLanding(int index)
    {
        if (!Showing || !World.IsHub) return;
        Moon moon = Moons.All[index];
        _moonIndex = index;
        if (!Save.Inst.IsUnlocked(moon))
        {
            ShowLocked(moon);
            return;
        }
        if (!Save.Inst.CanAfford(moon.Cost))
        {
            ShowNoFunds(moon.Name, moon.Cost);
            return;
        }
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = ConfirmAction.Land;
        _returnScreen = MenuScreen.Hub;
        TransitionTo(MenuScreen.Confirm);
    }

    private void StartDive() => StartDive(_moonIndex);

    private void StartDive(int index)
    {
        Show(false);
        if (Helper.IsHost()) Dive.Launch(Moons.All[index]);
        else Intents.Send(IntentKind.LaunchDive, index);
    }

    public void AutoStartNewGame()
    {
        _moonIndex = 0;
        ScreenFade.FadeOut(0.3f);
        BeginNewGame();
        ResetToNeutral();
    }

    private void BeginNewGame()
    {
        Show(false);
        Save.Set(new Save(GenType.Ship));
        _ = new CoroutineTask(Server.StartHost(newGame: true));
    }

    private static bool HasExistingRun => Saves.Inst != null && Saves.Inst.List.Count > 0;

    private void ContinueLatestSave() => LoadGameAt(Saves.Inst.List.Count - 1);

    private void LoadGameAt(int index)
    {
        _ = new CoroutineTask(LoadingThen(() =>
        {
            ScreenFade.FadeOut(0.3f);
            if (Main.SceneMode == SceneMode.Game) TearDownWorld();
            Saves.LoadSave(Saves.Inst.List[index]);
            _ = new CoroutineTask(Server.StartHost());
            ResetToNeutral();
        }));
    }

    private void OpenJoin()
    {
        Server.TryParseAddress(Settings.Inst.LastJoinAddress ?? "", out string host, out ushort port);
        _joinHostInput.Set(host);
        _joinPortInput.Set(port.ToString());
        _joinFocus = 0;
        TransitionTo(MenuScreen.Join);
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
            sb.Append($"{i + 1} > Day {save.day} ({save.PlayerCount} players)\n");
        }
        return sb.ToString();
    }

    private string RenderConfirm()
    {
        if (_confirmAction == ConfirmAction.NewGame)
            return "Start a brand new game?\n1 > Yes\n2 > No";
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
        if (_confirmAction == ConfirmAction.Moon)
        {
            Moon moon = Moons.All[_confirmIndex];
            return $"Travel to {moon.Name} for {Trade.Format(moon.Cost)}?\n1 > Yes\n2 > No";
        }
        if (_confirmAction == ConfirmAction.Land)
        {
            Moon moon = Moons.All[_moonIndex];
            return $"Land on {moon.Name}?\n1 > Yes\n2 > No";
        }
        if (_confirmAction is ConfirmAction.BellArmor or ConfirmAction.Ship)
        {
            UpgradeDetails(out string label, out int next, out int max, out int cost);
            return $"Buy {label} ({next}/{max}) for {Trade.Format(cost)}?\n1 > Yes\n2 > No";
        }
        if (_confirmAction == ConfirmAction.NoFunds || _confirmAction == ConfirmAction.Locked)
            return _confirmMessage + "\n1 > Back";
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
        if (Settings.Inst.AutoSaveIndex == 1) Saves.SaveGameNow();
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
