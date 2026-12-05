using UnityEngine;

public static class Tutorial
{
    private const int StepCount = 6;
    private const float StepFlashTime = 0.6f;
    private static readonly Color StepColor = new Color(1f, 0.82f, 0.4f);
    private static readonly Color StepFlashColor = new Color(1f, 1f, 1f);

    private static int _progress;
    private static float _stepFlash;
    private static bool _furnaceCrafted;
    private static bool _furnacePlaced;
    private static bool _plankCrafted;
    private static bool _shelfCrafted;
    private static bool _shelfPlaced;

    public static void Reset()
    {
        _progress = 0;
        _stepFlash = 0f;
        _furnaceCrafted = _furnacePlaced = _plankCrafted = _shelfCrafted = _shelfPlaced = false;
    }

    /// <summary>Advance objectives satisfied by inventory state or combined flags.</summary>
    public static void Update()
    {
        if (!Settings.Inst.TutorialEnabled) return;
        _stepFlash = Mathf.Max(0f, _stepFlash - Time.deltaTime);

        if (_progress == 2 && _furnaceCrafted && _furnacePlaced) Advance(3);
        else if (_progress == 3 && _plankCrafted) Advance(4);
        else if (_progress == 4 && _shelfCrafted && _shelfPlaced) Advance(5);
    }

    public static void OnCraft(ID id)
    {
        if (!Settings.Inst.TutorialEnabled) return;
        if (_progress == 1 && id == ID.WoodenShield) Advance(2);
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
        if (Settings.Inst.TutorialEnabled && _progress == 0) Advance(1);
    }

    public static void OnConsume(ID id)
    {
        if (Settings.Inst.TutorialEnabled && _progress == 5 && id == ID.CookedMeat) Advance(6);
    }

    /// <summary>Current objective text for the HUD, or "" once the tutorial is complete or disabled.</summary>
    public static string BuildHudText()
    {
        if (!Settings.Inst.TutorialEnabled || _progress >= StepCount) return "";

        string color = ColorUtility.ToHtmlStringRGB(Color.Lerp(StepColor, StepFlashColor, _stepFlash / StepFlashTime));
        return "> <color=#" + color + ">" + BuildLabel(_progress) + "</color>" + ProgressSuffix();
    }

    private static void Advance(int next)
    {
        _progress = next;
        _stepFlash = StepFlashTime;
        Audio.PlaySFX(SfxID.Notification);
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
