using Mirror;
using UnityEngine;

public class EnvironmentSync : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnIntChanged))] public int day;
    [SyncVar(hook = nameof(OnIntChanged))] public int quotaProgress;
    [SyncVar(hook = nameof(OnLightingChanged))] public EnvironmentType lighting = EnvironmentType.Sunrise;
    // Ambient weather phenomena, kept separate from the lighting so rain and thunder
    // can happen at any time of day.
    [SyncVar(hook = nameof(OnPhenomenaChanged))] public WeatherPhenomena phenomena;
    [SyncVar(hook = nameof(OnWindDirectionChanged))] public float windDirection;

    private void Update()
    {
        if (!isServer || Save.Inst == null) return;
        if (Save.Inst.day != day || Save.Inst.QuotaProgress != quotaProgress ||
            Save.Inst.weather != lighting ||
            Save.Inst.phenomena != phenomena || Save.Inst.windDirection != windDirection)
        {
            CopyFromSave();
        }
    }

    private void CopyFromSave()
    { 
        day = Save.Inst.day;
        quotaProgress = Save.Inst.QuotaProgress;
        lighting = Save.Inst.weather;
        phenomena = Save.Inst.phenomena;
        windDirection = Save.Inst.windDirection;
    }

    private void ApplyToSave()
    {
        if (isServer || Save.Inst == null) return;
        Save.Inst.day = day;
        Save.Inst.QuotaProgress = quotaProgress;
        Save.Inst.weather = lighting;
        Save.Inst.phenomena = phenomena;
        Save.Inst.windDirection = windDirection;
    }

    private void OnIntChanged(int _, int newValue) => ApplyToSave();
    private void OnLightingChanged(EnvironmentType _, EnvironmentType newValue) => ApplyToSave();
    private void OnPhenomenaChanged(WeatherPhenomena _, WeatherPhenomena newValue) => ApplyToSave();
    private void OnWindDirectionChanged(float _, float newValue) => ApplyToSave();
}
