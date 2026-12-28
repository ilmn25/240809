public static class Event
{
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        EncounterDirector.Subscribe();
        ExchangerResidency.Subscribe();
    }
}
 
