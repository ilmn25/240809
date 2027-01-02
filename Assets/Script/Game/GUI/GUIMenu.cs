using System.Collections;
using System.Text;
using UnityEngine;

public partial class GUIMenu
{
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
        if (Showing && !_transitioning) RenderLive();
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
            CancelRead();
            BellSignal.Menu = false;
        }
        if (Main.GUIMenu != null)
            Main.GUIMenu.gameObject.SetActive(isShow);
        if (isShow) Render();
    }

    private static void CancelRead()
    {
        if (!BellSignal.InFlightPost) BellSignal.Cancel();
    }

    public void ShowMain()
    {
        Showing = true;
        _transitioning = true;
        BellSignal.Reset(true);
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

    public void ShowDeath(bool faded = false)
    {
        if (_dying) return;
        _dying = true;
        Main.GameOver();
        _ = new CoroutineTask(DeathSequence(faded));
    }

    /// <summary>Fades to black, tears the world down, then reveals the Game Over screen
    /// over the empty scene so the death never pops up over the live world.</summary>
    private IEnumerator DeathSequence(bool faded)
    {
        if (!faded)
        {
            ScreenFade.FadeOut(0.6f);
            yield return new WaitForSeconds(0.8f);
        }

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
                _pendingKeybind = key;
                string label = $"bind {KeybindList[_keybindIndex].Label}";
                if (FindKeybindConflict(key) != null)
                    Ping(label, () => Confirm(ConfirmAction.Keybind, MenuScreen.Keybind), post: false);
                else
                    Ping(label, () => { ApplyKeybind(key); _rebinding = false; ShowKeybinds(); });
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
                if (n == 1) Ping("begin", () => TransitionTo(MenuScreen.Host), post: false);
                else if (n == 2) Ping("settings", () => OpenSettings(MenuScreen.Main), post: false);
                else if (n == 3) Ping("quit game", () => _ = new CoroutineTask(Quit()));
                break;

            case MenuScreen.Host:
                if (HasExistingRun)
                {
                    if (n == 1) Ping("continue", ContinueLatestSave);
                    else if (n == 2) Ping("new game", () => Confirm(ConfirmAction.NewGame, MenuScreen.Host), post: false);
                    else if (n == 3) Ping("load", () => OpenLoad(MenuScreen.Host), post: false);
                    else if (n == 4) Ping("join", OpenJoin, post: false);
                    else if (n == 5) Ping("copy ip", CopyHostAddress);
                }
                else
                {
                    if (n == 1) Ping("new game", StartNewGame);
                    else if (n == 2) Ping("load", () => OpenLoad(MenuScreen.Host), post: false);
                    else if (n == 3) Ping("join", OpenJoin, post: false);
                    else if (n == 4) Ping("copy ip", CopyHostAddress);
                }
                break;

            case MenuScreen.Hub:
                if (World.IsPort) SelectPortTerminal(n);
                else if (World.IsHub) SelectHubTerminal(n);
                else SelectDiveTerminal(n);
                break;

            case MenuScreen.Destination:
                if (n >= 1)
                {
                    int index = NthUnlockedDestination(n - 1);
                    if (index < 0) break;
                    Ping($"destination {Destinations.All[index].Name}", () =>
                    {
                        _destinationDetailIndex = index;
                        TransitionTo(MenuScreen.DestinationDetail);
                    }, post: false);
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
                if (n == 1) Ping("save", () => Confirm(ConfirmAction.Save, MenuScreen.Pause), World.IsHub ? null : "You can't save during a dive.", post: false);
                else if (n == 2) Ping("load", () => OpenLoad(MenuScreen.Pause), post: false);
                else if (n == 3) Ping("settings", () => OpenSettings(MenuScreen.Pause), post: false);
                else if (n == 4) Ping("quit to menu", () => _ = new CoroutineTask(QuitToMenu()));
                else if (n == 5 && Mirror.NetworkServer.active) Ping("copy ip", CopyHostAddress);
                break;

            case MenuScreen.Death:
                if (n == 1) Ping("restart", StartNewGame);
                else if (n == 2) Ping("load", () => OpenLoad(MenuScreen.Death), post: false);
                else if (n == 3) Ping("main menu", () => _ = new CoroutineTask(QuitToMenu()));
                break;

            case MenuScreen.Settings:
                if (n >= 1 && n <= SettingsScreens.Length) PingSetting(n - 1);
                break;

            case MenuScreen.Display:
                if (n >= 1 && n <= DisplayRows.Length) PingRow(DisplayRows[n - 1], () => CycleDisplay(n - 1));
                break;

            case MenuScreen.Audio:
                if (n >= 1 && n <= AudioRows.Length) PingRow(AudioRows[n - 1], () => CycleAudio(n - 1));
                break;

            case MenuScreen.Gameplay:
                if (n >= 1 && n <= GameplayRows.Length) PingRow(GameplayRows[n - 1], () => CycleGameplay(n - 1));
                break;

            case MenuScreen.Keybinds:
                HandleKeybindSelect(n);
                break;

            case MenuScreen.Load:
                if (n >= 1 && n <= 8)
                {
                    int index = _loadPage * 8 + (n - 1);
                    if (index < Saves.Inst.List.Count)
                        Ping($"load day {Saves.Inst.List[index].day}", () => Confirm(ConfirmAction.Load, MenuScreen.Load, index), post: false);
                }
                break;

            case MenuScreen.Confirm:
                if (n == 1) Ping("confirm", ConfirmExecute);
                else if (n == 2) Ping("cancel", () => TransitionTo(_returnScreen), post: false);
                break;
        }
    }

    private void ConfirmExecute()
    {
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
            StartNewGame();
        }
        else if (_confirmAction == ConfirmAction.Locked)
        {
            TransitionTo(_returnScreen);
        }
    }

    private void Render()
    {
        _scrollTask?.Stop();
        if (!Showing) return;
        RenderLive();
        float mult = Settings.ScrollSpeeds[Settings.Inst.ScrollSpeedIndex];
        int speed = Mathf.RoundToInt(1150 * mult);
        _scrollTask = TextScroller.HandleScroll(Main.GUIMenu, speed: speed);
    }

    private void RenderNoScroll()
    {
        _scrollTask?.Stop();
        if (!Showing) return;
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

    private void Ping(string label, System.Action onAck, string reject = null, bool post = true, float settleDelay = BellSignal.AckResolveDelay)
    {
        Audio.PlaySFX(SfxID.Text);
        BellSignal.Menu = !IsTerminalScreen;
        BellSignal.Send(label, onAck, reject, post, settleDelay);
    }

    private void PingRow(string label, System.Action onAck) => Ping(label.ToLowerInvariant(), onAck);

    private static string Row(int number, string label) => $"{number} > Ping · {label}";

    private static string Rows(params string[] labels)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < labels.Length; i++)
            sb.Append(i > 0 ? "\n" : "").Append(Row(i + 1, labels[i]));
        return sb.ToString();
    }

    private static string Rows(string[] labels, string[] values)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < labels.Length; i++)
            sb.Append(i > 0 ? "\n" : "").Append(Row(i + 1, $"{labels[i]}: {values[i]}"));
        return sb.ToString();
    }

    private void Confirm(ConfirmAction action, MenuScreen returnScreen, int index = -1)
    {
        _confirmAction = action;
        _confirmIndex = index;
        _returnScreen = returnScreen;
        TransitionTo(MenuScreen.Confirm);
    }

    private void OpenLoad(MenuScreen returnScreen)
    {
        _loadReturn = returnScreen;
        _loadPage = 0;
        TransitionTo(MenuScreen.Load);
    }

    private void OpenSettings(MenuScreen returnScreen)
    {
        _settingsReturn = returnScreen;
        ShowSettings();
    }

    private void StartNewGame()
    {
        _destinationIndex = 0;
        BeginNewGame();
    }

    private string SignalText() =>
        _screen == MenuScreen.DestinationDetail ? BellSignal.Text(1) : BellSignal.Text();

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
        return result + Rows("Restart", "Load", "Main Menu");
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
            MenuScreen.Pause => Header("Pause") + RenderPause(),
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
        CancelRead();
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
            bool valid = Server.TryParseAddress(address, out _, out _);
            Ping($"join {address}", () =>
            {
                Settings.Inst.LastJoinAddress = address;
                Settings.Save();
                _ = new CoroutineTask(Server.StartClient(address));
                Show(false);
            }, valid ? null : "That address is not valid.");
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

    private string RenderMain() => Rows("Begin", "Settings", "Quit Game");

    private string RenderPause() =>
        Rows("Save", "Load", "Settings", "Quit to Menu") +
        (Mirror.NetworkServer.active ? "\n\nIP: " + Server.HostEndpoint() + "\n" + Row(5, "Copy IP Address") : "");

    private string RenderJoin()
    {
        string ipLine = (_joinFocus == 0 ? "> " : "  ") + "IP: " + _joinHostInput.Render(_joinFocus == 0 ? '|' : '\0');
        string portLine = (_joinFocus == 1 ? "> " : "  ") + "Port: " + _joinPortInput.Render(_joinFocus == 1 ? '|' : '\0');
        return ipLine + "\n" + portLine + "\n\nTab > Switch\nEnter > Join\nArrows > Move cursor\nBackspace > Erase";
    }

    private void BuyUpgrade(bool bell, int level, int max, int cost)
    {
        if (level >= max) return;
        string reject = Save.Inst.CanAfford(cost) ? null : bell
            ? "You do not have enough credit for the bell armor."
            : "You do not have enough credit for a bigger ship.";
        Ping(bell ? "bell armor" : "ship", () =>
        {
            bool bought = bell ? Save.Inst.TryBuyBellArmor() : Save.Inst.TryBuyShip();
            if (bought)
            {
                Saves.SaveGameNow();
                Ship.RebuildHub();
            }
            Render();
        }, reject, settleDelay: CollectionBell.SettleDelay);
    }

    private string RenderHost() =>
        Rows(HasExistingRun ? new[] { "Continue", "New Game", "Load", "Join" } : new[] { "New Game", "Load", "Join" }) +
        "\n\nIP: " + Server.HostEndpoint() + "\n" + Row(HasExistingRun ? 5 : 4, "Copy IP Address");

    private string RenderTerminal() =>
        World.IsPort ? Rows("Extraction") : World.IsHub ? RenderHubTerminal() : RenderDiveTerminal();

    private void SelectPortTerminal(int n)
    {
        if (n == 1) PingLeave("extraction", Dive.DepartPort);
    }

    private void PingLeave(string label, System.Action leave) =>
        Ping(label, () => { Show(false); leave(); }, settleDelay: CollectionBell.SettleDelay);

    private string RenderHubTerminal()
    {
        Destination destination = Destinations.All[_destinationIndex];
        string status = Destinations.HasUmbra(destination) ? "Umbra" : destination.CurrentWeather.ToString();
        return Rows($"Land on {destination.Name} ({status})", "Destination", "Upgrades", "Call Collection Bell");
    }

    private static readonly string DiveTerminalOptions = Rows("Call Collection Bell", "Extraction");

    private static string RenderDiveTerminal()
    {
        if (!CollectionBell.HasBell) return DiveTerminalOptions;

        string hold = $"\n\nCollection bell out · {Trade.Format(Dive.Cargo)} in its hold";
        float countdown = CollectionBell.Countdown;
        if (countdown > 0f) hold += $" · {Mathf.CeilToInt(countdown)}s";
        return DiveTerminalOptions + hold;
    }

    private void SelectHubTerminal(int n)
    {
        if (n == 1) PingLanding();
        else if (n == 2) Ping("destination", () => TransitionTo(MenuScreen.Destination), post: false);
        else if (n == 3) Ping("upgrades", () => TransitionTo(MenuScreen.Upgrades), post: false);
        else if (n == 4) PingCollectionBell();
    }

    private void SelectDiveTerminal(int n)
    {
        if (n == 1) PingCollectionBell();
        else if (n == 2) PingLeave("extraction", Dive.Leave);
    }

    private void PingLanding()
    {
        Destination destination = Destinations.All[_destinationIndex];
        if (!Save.Inst.IsUnlocked(destination)) { ShowLocked(destination); return; }
        string reject = Save.Inst.CanAfford(destination.Cost) ? null : $"You do not have enough credit to land on {destination.Name}.";
        int index = _destinationIndex;
        Ping($"land {destination.Name}", () => Land(index), reject, settleDelay: CollectionBell.SettleDelay);
    }

    private void PingCollectionBell() =>
        Ping("call collection bell", () =>
        {
            CollectionBell.Call();
            ShowToast("Collection bell called.");
        }, CollectionBell.HasBell ? "A collection bell is already out." : null, settleDelay: CollectionBell.SettleDelay);

    private string RenderUpgrades() =>
        UpgradeRow(1, "Bell armor", Save.Inst.BellArmor, Save.MaxBellArmor, Save.Inst.BellArmorCost) +
        UpgradeRow(2, $"Ship {Ship.Side}x{Ship.Side}", Save.Inst.ShipLevel, Ship.MaxLevel, Save.Inst.ShipCost);

    private static string UpgradeRow(int number, string label, int level, int max, int cost) =>
        Row(number, $"{label} ({level}/{max}): {UpgradeCost(level >= max, cost)}") + "\n";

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
            bool umbra = Destinations.HasUmbra(destination);
            string status = umbra ? "Umbra" : destination.CurrentWeather.ToString();
            string label = $"{(i == _destinationIndex ? "* " : "")}{destination.Name} · {status}";
            if (umbra) label = $"<color={Trade.ShortageColor}>{label}</color>";
            sb.Append(Row(number++, label)).Append('\n');
        }
        return sb.ToString();
    }

    private string RenderDestinationDetail()
    {
        Destination destination = Destinations.All[_destinationDetailIndex];
        bool umbra = Destinations.HasUmbra(destination);
        string status = umbra ? "Umbra" : destination.CurrentWeather.ToString();
        string warning = umbra ? $"<color={Trade.ShortageColor}>An umbra hangs over this landing — land and they will swarm you.</color>\n" : "";
        return $"{destination.Difficulty} · {status} · {Trade.Format(destination.Cost)}\n" +
               warning +
               destination.Flavor + "\n\n" +
               Row(1, "Travel");
    }

    private void PickDestination(int index)
    {
        Destination destination = Destinations.All[index];
        if (!Save.Inst.IsUnlocked(destination))
        {
            ShowLocked(destination);
            return;
        }
        string reject = index == _destinationIndex ? $"You are already at {destination.Name}."
            : !Save.Inst.CanAfford(destination.Cost) ? $"You do not have enough credit to travel to {destination.Name}."
            : null;
        Ping($"travel {destination.Name}", () =>
        {
            _destinationIndex = index;
            TransitionTo(MenuScreen.Destination);
        }, reject);
    }

    private void ShowLocked(Destination destination)
    {
        Audio.PlaySFX(SfxID.Text);
        _confirmMessage = $"{destination.Name} is out of reach — {DestinationUnlocks.HintFor(destination.Unlock)}";
        Confirm(ConfirmAction.Locked, _screen);
    }

    private static string UpgradeCost(bool maxed, int cost) =>
        maxed ? "MAX" : Trade.Colored(Trade.Format(cost), Save.Inst.CanAfford(cost));

    private void Land(int index)
    {
        if (!World.IsHub) return;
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
        Destination debugLanding = Settings.Inst.DebugSkip ? Destinations.All[0] : null;
        Save save = new Save(debugLanding != null ? GenType.Abyss : GenType.Port);
        Save.Set(save);
        if (debugLanding != null) ApplyDebugLanding(save, debugLanding);
        _ = new CoroutineTask(Server.StartHost(newGame: true));
    }

    private static void ApplyDebugLanding(Save save, Destination destination)
    {
        save.SetDestination(destination);
        save.umbra = Destinations.HasUmbra(destination);
        WeatherPhenomena weather = destination.CurrentWeather;
        if (save.umbra) weather |= WeatherPhenomena.Umbra;
        if ((weather & WeatherPhenomena.Wind) != 0) save.windDirection = Random.Range(0f, 360f);
        save.phenomena = weather;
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
            sb.Append(Row(i + 1, $"Day {save.day} ({save.PlayerCount} players)")).Append('\n');
        }
        return sb.ToString();
    }

    private string RenderConfirm()
    {
        if (_confirmAction == ConfirmAction.Locked) return _confirmMessage;
        string question = _confirmAction switch
        {
            ConfirmAction.NewGame => "Start a brand new game?",
            ConfirmAction.Save => "Save the game?",
            ConfirmAction.Load => $"Load Day {Saves.Inst.List[_confirmIndex].day}?",
            ConfirmAction.Keybind => $"\"{_pendingKeybind}\" is already bound to {FindKeybindConflict(_pendingKeybind)}.\nOverwrite {KeybindList[_keybindIndex].Label}?",
            _ => null
        };
        return question == null ? "" : question + "\n" + Rows("Yes", "No");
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
