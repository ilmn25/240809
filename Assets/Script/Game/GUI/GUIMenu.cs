using System.Collections;
using System.Text;
using UnityEngine;

public partial class GUIMenu
{
    private const float ExtractionSettleDelay = 2f;

    private enum MenuScreen { Main, Host, Join, Hub, Destination, DestinationDetail, Upgrades, Pause, Settings, Display, Audio, Gameplay, Keybinds, Keybind, Load, Confirm, Death }
    private enum ConfirmAction { None, Save, Load, Keybind, Locked, NewGame }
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

    public GUIMenu()
    {
        BellSignal.Changed += OnSignalChanged;
    }

    public bool TerminalShowing => Showing && IsTerminalScreen;

    private void OnSignalChanged()
    {
        if (Showing && !_transitioning && ShowsSignal) RenderLive();
    }

    private static bool TerminalInReach()
    {
        if (Main.Player == null || Dive.Bell?.Machine == null) return false;
        return Helper.SquaredDistance(Main.Player.transform.position, Dive.Bell.Machine.transform.position) <=
               ItemRecipe.Reach * ItemRecipe.Reach;
    }

    private bool IsTerminalScreen =>
        _screen == MenuScreen.Hub ||
        _screen == MenuScreen.Destination ||
        _screen == MenuScreen.DestinationDetail ||
        _screen == MenuScreen.Upgrades ||
        (_screen == MenuScreen.Confirm && (_returnScreen == MenuScreen.Hub || _returnScreen == MenuScreen.Destination || _returnScreen == MenuScreen.DestinationDetail || _returnScreen == MenuScreen.Upgrades));

    private int _destinationIndex;
    private int _destinationDetailIndex;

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
        BellSignal.Reset();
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

        if (IsTerminalScreen && !TerminalInReach())
        {
            Show(false);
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
                TransitionTo(MenuScreen.Host);
                break;
            case MenuScreen.Hub:
                Show(false);
                break;
            case MenuScreen.Destination:
            case MenuScreen.Upgrades:
                TransitionTo(MenuScreen.Hub);
                break;
            case MenuScreen.DestinationDetail:
                TransitionTo(MenuScreen.Destination);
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
                if (n == 1) PingBegin();
                else if (n == 2) PingSettings();
                else if (n == 3) PingQuit();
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
                    if (n == 1) { Audio.PlaySFX(SfxID.Text); _destinationIndex = 0; BeginNewGame(); }
                    else if (n == 2) { Audio.PlaySFX(SfxID.Text); _loadReturn = MenuScreen.Host; _loadPage = 0; TransitionTo(MenuScreen.Load); }
                    else if (n == 3) { Audio.PlaySFX(SfxID.Text); OpenJoin(); }
                    else if (n == 4) { Audio.PlaySFX(SfxID.Text); CopyHostAddress(); }
                }
                break;

            case MenuScreen.Hub:
                if (World.IsHub) SelectHubTerminal(n);
                else SelectDiveTerminal(n);
                break;

            case MenuScreen.Destination:
                if (n >= 1)
                {
                    int index = NthUnlockedDestination(n - 1);
                    if (index < 0) break;
                    Audio.PlaySFX(SfxID.Text);
                    _destinationDetailIndex = index;
                    TransitionTo(MenuScreen.DestinationDetail);
                }
                break;

            case MenuScreen.DestinationDetail:
                if (n == 1) PickDestination(_destinationDetailIndex);
                break;

            case MenuScreen.Upgrades:
                if (n == 1) BuyUpgrade(true, Save.Inst.BellArmor, Save.MaxBellArmor, Save.Inst.BellArmorCost);
                else if (n == 2) BuyUpgrade(false, Save.Inst.ShipLevel, Ship.MaxLevel, Save.Inst.ShipCost);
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
                if (n == 1) { Audio.PlaySFX(SfxID.Text); _destinationIndex = 0; BeginNewGame(); }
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
        else if (_confirmAction == ConfirmAction.NewGame)
        {
            _destinationIndex = 0;
            BeginNewGame();
        }
        else if (_confirmAction == ConfirmAction.Locked)
        {
            TransitionTo(_returnScreen);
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
        var sb = new StringBuilder(BuildText().TrimEnd('\n'));
        if (HasBack()) sb.Append("\n\nESC > Back");
        string signal = SignalText();
        if (signal.Length > 0) sb.Append("\n\n").Append(signal);
        if (_toast != null) sb.Append("\n\n").Append(_toast);
        Main.GUIMenu.text = sb.ToString();
    }

    private bool ShowsSignal => _screen is MenuScreen.Main or MenuScreen.Hub or MenuScreen.Destination or MenuScreen.DestinationDetail or MenuScreen.Upgrades;

    private string SignalText() =>
        !ShowsSignal ? "" : _screen == MenuScreen.DestinationDetail ? BellSignal.Text(1) : BellSignal.Text();

    private bool HasBack() => _screen is not (MenuScreen.Main or MenuScreen.Death);

    private string RenderDeath()
    {
        string result;
        if (!Dive.Resolved) result = "";
        else if (Dive.QuotaMissed)
            result = "The quota went unmet. The company is done with you.\n\n";
        else if (Dive.LastExtracted)
            result = $"Extracted {Trade.Format(Dive.LastCargo)}.\nBanked.\n\n";
        else
            result = "The dive party is lost.\n" +
                     (Dive.LastCargo > 0 ? $"Lost {Trade.Format(Dive.LastCargo)} in cargo.\n\n" : "\n");
        return result + "1 > Next Dive\n2 > Load\n3 > Main Menu";
    }

    private string BuildText()
    {
        return _screen switch
        {
            MenuScreen.Main => Header("MORIMORI") + RenderMain(),
            MenuScreen.Host => Header("Host") + RenderHost(),
            MenuScreen.Join => Header("Join") + RenderJoin(),
            MenuScreen.Hub => Header("Terminal") + RenderTerminal(),
            MenuScreen.Destination => Header("Destinations") + RenderDestinations(),
            MenuScreen.DestinationDetail => Header(Destinations.All[_destinationDetailIndex].Name) + RenderDestinationDetail(),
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

    private void BuyUpgrade(bool bell, int level, int max, int cost)
    {
        if (level >= max) return;
        Audio.PlaySFX(SfxID.Text);
        string reject = Save.Inst.CanAfford(cost) ? null : bell
            ? "You do not have enough credit for the bell armor."
            : "You do not have enough credit for a bigger ship.";
        BellSignal.Send(bell ? "bell armor" : "ship", () =>
        {
            bool bought = bell ? Save.Inst.TryBuyBellArmor() : Save.Inst.TryBuyShip();
            if (bought)
            {
                Saves.SaveGameNow();
                Ship.RebuildHub();
            }
            Render();
        }, reject, post: true);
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

    private static string RenderMain() =>
        "1 > Ping · Begin\n" +
        "2 > Ping · Settings\n" +
        "3 > Ping · Quit Game";

    private void PingBegin()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("begin", () => TransitionTo(MenuScreen.Host), post: true);
    }

    private void PingSettings()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("settings", () => { _settingsReturn = MenuScreen.Main; ShowSettings(); });
    }

    private void PingQuit()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("quit game", () => _ = new CoroutineTask(Quit()), post: true);
    }

    private static string RenderHubTerminal() =>
        "1 > Ping · Land\n" +
        "2 > Ping · Destination\n" +
        "3 > Ping · Upgrades\n" +
        "4 > Ping · Call Collection Bell";

    private string RenderDiveTerminal()
    {
        const string options = "1 > Ping · Call Collection Bell\n2 > Ping · Extraction";
        if (!CollectionBell.HasBell) return options;

        string hold = $"\n\nCollection bell out · {Trade.Format(Dive.Cargo)} in its hold";
        float countdown = CollectionBell.Countdown;
        if (countdown > 0f) hold += $" · {Mathf.CeilToInt(countdown)}s";
        return options + hold;
    }

    private void SelectHubTerminal(int n)
    {
        if (n == 1) PingLanding();
        else if (n == 2) PingDestination();
        else if (n == 3) PingUpgrades();
        else if (n == 4) PingCollectionBell();
    }

    private void SelectDiveTerminal(int n)
    {
        if (n == 1) PingCollectionBell();
        else if (n == 2) PingExtraction();
    }

    private void PingLanding()
    {
        Destination destination = Destinations.All[_destinationIndex];
        if (!Save.Inst.IsUnlocked(destination)) { ShowLocked(destination); return; }
        Audio.PlaySFX(SfxID.Text);
        string reject = Save.Inst.CanAfford(destination.Cost) ? null : $"You do not have enough credit to land on {destination.Name}.";
        int index = _destinationIndex;
        BellSignal.Send($"land {destination.Name}", () => Land(index), reject, post: true);
    }

    private void PingDestination()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("destination", () => TransitionTo(MenuScreen.Destination));
    }

    private void PingUpgrades()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("upgrades", () => TransitionTo(MenuScreen.Upgrades));
    }

    private void PingCollectionBell()
    {
        Audio.PlaySFX(SfxID.Text);
        if (CollectionBell.HasBell)
        {
            ShowToast("A collection bell is already out.");
            return;
        }
        BellSignal.Send("call collection bell", () =>
        {
            CollectionBell.Call();
            ShowToast("Collection bell called.");
        }, post: true);
    }

    private void PingExtraction()
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Send("extraction", () =>
        {
            Show(false);
            Dive.Leave();
        }, post: true, settleDelay: ExtractionSettleDelay);
    }

    private string RenderUpgrades() =>
        UpgradeRow(1, "Bell armor", Save.Inst.BellArmor, Save.MaxBellArmor, Save.Inst.BellArmorCost) +
        UpgradeRow(2, $"Ship {Ship.Side}x{Ship.Side}", Save.Inst.ShipLevel, Ship.MaxLevel, Save.Inst.ShipCost);

    private static string UpgradeRow(int number, string label, int level, int max, int cost) =>
        $"{number} > {label} ({level}/{max}): {UpgradeCost(level >= max, cost)}\n";

    private static int NthUnlockedDestination(int ordinal)
    {
        int seen = 0;
        for (int i = 0; i < Destinations.All.Length; i++)
        {
            if (!Save.Inst.IsUnlocked(Destinations.All[i])) continue;
            if (seen++ == ordinal) return i;
        }
        return -1;
    }

    private string RenderDestinations()
    {
        var sb = new StringBuilder();
        int number = 1;
        for (int i = 0; i < Destinations.All.Length; i++)
        {
            Destination destination = Destinations.All[i];
            if (!Save.Inst.IsUnlocked(destination)) continue;
            sb.Append($"{number++} > {(i == _destinationIndex ? "* " : "")}{destination.Name} · {destination.CurrentWeather}\n");
        }
        return sb.ToString();
    }

    private string RenderDestinationDetail()
    {
        Destination destination = Destinations.All[_destinationDetailIndex];
        return $"{destination.Difficulty} · {destination.CurrentWeather} · {Trade.Format(destination.Cost)}\n" +
               destination.Flavor + "\n\n" +
               "1 > Travel";
    }

    private void PickDestination(int index)
    {
        Destination destination = Destinations.All[index];
        if (!Save.Inst.IsUnlocked(destination))
        {
            ShowLocked(destination);
            return;
        }
        Audio.PlaySFX(SfxID.Text);
        string reject = index == _destinationIndex ? $"You are already at {destination.Name}."
            : !Save.Inst.CanAfford(destination.Cost) ? $"You do not have enough credit to travel to {destination.Name}."
            : null;
        BellSignal.Send($"travel {destination.Name}", () =>
        {
            _destinationIndex = index;
            TransitionTo(MenuScreen.Destination);
        }, reject, post: true);
    }

    private void ShowLocked(Destination destination)
    {
        Audio.PlaySFX(SfxID.Text);
        _confirmAction = ConfirmAction.Locked;
        _confirmMessage = $"{destination.Name} is out of reach — {DestinationUnlocks.HintFor(destination.Unlock)}";
        _returnScreen = _screen;
        TransitionTo(MenuScreen.Confirm);
    }

    private static string UpgradeCost(bool maxed, int cost) =>
        maxed ? "MAX" : Trade.Colored(Trade.Format(cost), Save.Inst.CanAfford(cost));

    private void Land(int index)
    {
        if (!Showing || !World.IsHub) return;
        Destination destination = Destinations.All[index];
        _destinationIndex = index;
        if (!Save.Inst.IsUnlocked(destination))
        {
            ShowLocked(destination);
            return;
        }
        StartDive(index);
    }

    private void StartDive(int index)
    {
        Show(false);
        if (Helper.IsHost()) Dive.Launch(Destinations.All[index]);
        else Intents.Send(IntentKind.LaunchDive, index);
    }

    public void AutoStartNewGame()
    {
        _destinationIndex = 0;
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
        if (_confirmAction == ConfirmAction.Locked)
            return _confirmMessage;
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
