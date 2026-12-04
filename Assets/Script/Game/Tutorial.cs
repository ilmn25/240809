/// <summary>Linear early-game tutorial shown in the HUD; game systems report
/// events (craft, place, chop, consume) and advance the current objective.</summary>
public static class Tutorial
{
    private const int StepCount = 6;

    private static int _progress;
    private static bool _furnaceCrafted;
    private static bool _furnacePlaced;
    private static bool _plankCrafted;
    private static bool _shelfCrafted;
    private static bool _shelfPlaced;

    public static void Reset()
    {
        _progress = 0;
        _furnaceCrafted = _furnacePlaced = _plankCrafted = _shelfCrafted = _shelfPlaced = false;
    }

    /// <summary>Advance objectives satisfied by inventory state or combined flags.</summary>
    public static void Update()
    {
        if (!Settings.Inst.TutorialEnabled) return;
        if (_progress == 2 && _furnaceCrafted && _furnacePlaced) _progress = 3;
        else if (_progress == 3 && _plankCrafted) _progress = 4;
        else if (_progress == 4 && _shelfCrafted && _shelfPlaced) _progress = 5;
    }

    public static void OnCraft(ID id)
    {
        if (!Settings.Inst.TutorialEnabled) return;
        if (_progress == 1 && id == ID.WoodenShield) _progress = 2;
        else if (_progress == 2 && id == ID.Furnace) _furnaceCrafted = true;
        else if (_progress == 3 && id == ID.Plank) _plankCrafted = true;
        else if (_progress == 4 && id == ID.Shelf) _shelfCrafted = true;
    }

    public static void OnPlaced(ID structure)
    {
        if (!Settings.Inst.TutorialEnabled) return;
        if (_progress == 2 && structure == ID.Furnace) _furnacePlaced = true;
        else if (_progress == 4 && structure == ID.Shelf) _shelfPlaced = true;
    }

    public static void OnFallenLogChopped()
    {
        if (Settings.Inst.TutorialEnabled && _progress == 0) _progress = 1;
    }

    public static void OnConsume(ID id)
    {
        if (Settings.Inst.TutorialEnabled && _progress == 5 && id == ID.CookedMeat) _progress = 6;
    }

    /// <summary>Current objective text for the HUD, or "" once the tutorial is complete or disabled.</summary>
    public static string BuildHudText()
    {
        if (!Settings.Inst.TutorialEnabled || _progress >= StepCount) return "";
        return "> <color=#FFD166>" + BuildLabel(_progress) + "</color>" + ProgressSuffix();
    }

    private static string BuildLabel(int i) => i switch
    {
        0 => "obtain a hatchet and chop a fallen log with it",
        1 => "craft a wooden shield",
        2 => "craft and place a furnace from a toolbench",
        3 => "make planks from a sawmill",
        4 => "craft and place a shelf",
        5 => "cook meat on a campfire and eat it",
        _ => "",
    };

    private static string ProgressSuffix()
    {
        return _progress switch
        {
            2 => $" <color=#9AA0A6>(furnace {(_furnacePlaced ? 1 : 0)}/1)</color>",
            3 => $" <color=#9AA0A6>(planks {(_plankCrafted ? 1 : 0)}/1)</color>",
            4 => $" <color=#9AA0A6>(shelf {(_shelfPlaced ? 1 : 0)}/1)</color>",
            _ => "",
        };
    }
}
