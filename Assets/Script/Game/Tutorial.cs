/// <summary>Linear early-game tutorial shown in the HUD; game systems report
/// events (craft, place, chop, consume) and advance the current objective.</summary>
public static class Tutorial
{
    private const int StepCount = 4;

    private static int _progress;
    private static bool _toolbenchCrafted;
    private static bool _toolbenchPlaced;

    public static void Reset()
    {
        _progress = 0;
        _toolbenchCrafted = _toolbenchPlaced = false;
    }

    /// <summary>Advance objectives satisfied by inventory state or combined flags.</summary>
    public static void Update()
    {
        if (Settings.Inst.TutorialEnabled && _progress == 1 && _toolbenchCrafted && _toolbenchPlaced)
            _progress = 2;
    }

    public static void OnCraft(ID id)
    {
        if (Settings.Inst.TutorialEnabled && _progress == 1 && id == ID.Workbench)
            _toolbenchCrafted = true;
    }

    public static void OnPlaced(ID structure)
    {
        if (!Settings.Inst.TutorialEnabled) return;
        if (_progress == 1 && structure == ID.Workbench) _toolbenchPlaced = true;
        else if (_progress == 2 && structure == ID.Shelf) _progress = 3;
    }

    public static void OnFallenLogChopped()
    {
        if (Settings.Inst.TutorialEnabled && _progress == 0) _progress = 1;
    }

    public static void OnConsume(ID id)
    {
        if (Settings.Inst.TutorialEnabled && _progress == 3 && id == ID.CookedMeat) _progress = 4;
    }

    /// <summary>Current objective text for the HUD, or "" once the tutorial is complete or disabled.</summary>
    public static string BuildHudText()
    {
        if (!Settings.Inst.TutorialEnabled || _progress >= StepCount) return "";
        return "> " + BuildLabel(_progress) + ProgressSuffix();
    }

    private static string BuildLabel(int i) => i switch
    {
        0 => "obtain a hatchet and chop a fallen log with it",
        1 => "craft and place a toolbench",
        2 => "craft a shelf at the toolbench and place it",
        3 => "cook meat on a campfire and eat it",
        _ => "",
    };

    private static string ProgressSuffix()
    {
        Storage storage = Main.PlayerInfo?.Storage;
        return _progress switch
        {
            1 => $" (logs {storage?.Count(ID.Log) ?? 0}/5, flint {storage?.Count(ID.Flint) ?? 0}/3, sticks {storage?.Count(ID.Sticks) ?? 0}/3)",
            _ => "",
        };
    }
}
