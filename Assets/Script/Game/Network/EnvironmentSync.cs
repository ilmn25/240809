using Mirror;
using UnityEngine;

public class EnvironmentSync : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnDayChanged))] public int day;
    [SyncVar(hook = nameof(OnLightingChanged))] public EnvironmentType lighting = EnvironmentType.Sunrise;
    // Ambient weather phenomena, kept separate from the lighting so rain and thunder
    // can happen at any time of day.
    [SyncVar(hook = nameof(OnPhenomenaChanged))] public WeatherPhenomena phenomena;
    // The Maw's daily quota state, so clients' Save.Inst stays consistent with the
    // host (the host owns the quota logic in Environment's day cycle / MawQuota).
    [SyncVar(hook = nameof(OnMawQuotaChanged))] public int mawQuota;
    [SyncVar(hook = nameof(OnMawPaidChanged))] public int mawPaid;

    private void Update()
    {
        if (!isServer || Save.Inst == null) return;
        if (Save.Inst.day != day || Save.Inst.weather != lighting ||
            Save.Inst.phenomena != phenomena ||
            Save.Inst.mawQuota != mawQuota || Save.Inst.mawPaid != mawPaid)
        {
            CopyFromSave();
        }
    }

    private void CopyFromSave()
    { 
        day = Save.Inst.day;
        lighting = Save.Inst.weather;
        phenomena = Save.Inst.phenomena;
        mawQuota = Save.Inst.mawQuota;
        mawPaid = Save.Inst.mawPaid;
    }

    private void ApplyToSave()
    {
        if (isServer || Save.Inst == null) return;
        Save.Inst.day = day;
        Save.Inst.weather = lighting;
        Save.Inst.phenomena = phenomena;
        Save.Inst.mawQuota = mawQuota;
        Save.Inst.mawPaid = mawPaid;
    }

    private void OnDayChanged(int _, int newValue) => ApplyToSave();
    private void OnLightingChanged(EnvironmentType _, EnvironmentType newValue) => ApplyToSave();
    private void OnPhenomenaChanged(WeatherPhenomena _, WeatherPhenomena newValue) => ApplyToSave();
    private void OnMawQuotaChanged(int _, int newValue) => ApplyToSave();
    private void OnMawPaidChanged(int _, int newValue) => ApplyToSave();
}
