using UnityEngine;

public class BarkModule : DynamicModule
{
    public static readonly Color WarnColor = Color.white;
    public static readonly Color NpcWarnColor = new Color(0.55f, 0.9f, 1f);
    public static readonly Color SiegeWarnColor = new Color(1f, 0.35f, 0.3f);

    private const float HungryFraction = 0.35f;
    private const float HurtCooldown = 8f;
    private const float HungerCooldown = 20f;
    private const float NeedCooldown = 30f;
    private const float WeatherCooldown = 30f;
    private const float ThunderCooldown = 15f;

    private static readonly string[] PlayerChatter =
    {
        "Chores won't walk themselves.", "Soon as the sun sets, I'm inside.",
        "Long road, but the wagon holds.", "Weather's fair. Better use it.",
        "Need to stock up before dark.", "Every road out here ends in mud.",
        "My boots weren't made for this.", "Not a soul for miles.",
    };

    private static readonly string[] HubChatter =
    {
        "All dressed up and nowhere to dig.",
        "This platform gets smaller every day.",
        "Waiting on a bell. Story of my life.",
        "Somebody should sweep this deck.",
        "Next dive can't come soon enough.",
    };

    private static readonly string[] QuotaMetLines =
    {
        "We did it! Quota's met!", "That's the quota. We keep our jobs.",
        "Quota filled. Finally.", "Ha! Not fired today.",
    };

    private static readonly string[] QuotaFailedLines =
    {
        "No, no, no... that was the deadline.", "The quota... we didn't make it.",
        "Ahhh! The company's going to fire us!", "That's it. We're done for.",
    };

    private static readonly string[] PlayerHungry =
    {
        "I'm getting hungry.", "My stomach's growling.", "I could eat a whole boar.",
        "Food. Need food.", "Just a bite. Anything.",
    };

    private static readonly string[] PlayerStarving =
    {
        "I'm starving!", "I'm going to waste away out here.", "So hungry I could scream.",
        "Please... anything edible.", "My hands won't stop shaking.",
    };

    // A hurt player just moans; complaints are for NPCs taking a friendly hit.
    private static readonly string[] PlayerMoans = { "Agh...", "Ngh!", "Ugh...", "Gah!", "Argh!" };
    private static readonly string[] PlayerPainedMoans = { "Nnngh...", "Agh...", "*pained groan*", "Hnngh...", "Not... like this..." };

    private static readonly string[] NpcChatter =
    {
        "Fine goods, all of it.", "Business has been slow.", "Mind the mud, friend.",
        "A strange night, isn't it?", "I've seen worse roads. Not many.",
        "Keep your coin close.", "Buy something. Anything. Please.",
    };

    private static readonly string[] NpcShoved =
    {
        "Hey! Watch it!", "Ow! Ruffian!", "I bruise easily, you know.",
        "Have some manners!", "Was that necessary?!", "Barbarian!",
    };

    private static readonly string[] WeaponBrokeLines =
    {
        "My weapon broke!", "It snapped!", "Damn, it broke!", "I'm unarmed!",
        "Not again...", "Just my luck!",
    };

    private static readonly string[] ArmorLines =
    {
        "Guard up.", "Feels sturdier.", "Armor on.", "I can take a hit now.", "Let them try.",
    };

    private static readonly string[] ConsumeLines =
    {
        "Mmh, good.", "That hits the spot.", "Better.", "Tasty.", "Ah, that's better.",
        "Not bad, out here.",
    };

    private static readonly string[] PlayerNeedsHeal =
    {
        "I need a heal!", "I'm hurt bad!", "Patch me up!", "I could use a potion!",
        "Any healing on you?", "I won't last long like this!",
    };

    private static readonly string[] PlayerNeedsShield =
    {
        "I need a shield!", "I'm fighting bare!", "Some armor would help!",
        "I need something to block with!", "Not a scrap of armor on me!",
    };

    private static readonly string[] PlayerNeedsWeapon =
    {
        "I need a weapon!", "I'm unarmed!", "Give me something to fight with!",
        "My bare hands won't cut it!", "I can't fight like this!",
    };

    private static readonly string[] PlayerNeedsAmmo =
    {
        "I need ammo!", "I'm out of bullets!", "No rounds left!", "Somebody got ammo?",
    };

    private static readonly string[] PlayerNeedsTorch =
    {
        "I need a torch!", "It's dark — I need light!", "Can't see a thing out here!",
        "Some light, please!",
    };

    private static readonly string[] PlayerWindy =
    {
        "Blast this wind!", "The windy's pushing me back!", "Hard to walk against this.",
        "Hold your ground, the wind's fierce.", "Where's my hat?!",
    };

    private static readonly string[] PlayerRain =
    {
        "Rain. Wonderful.", "Soaked through already.", "I hate the rain.",
        "Grey skies again.", "Wet boots, again.",
    };

    private static readonly string[] PlayerSnow =
    {
        "Snow's falling.", "Cold... need warmth.", "Brr. Snow's setting in.", "My fingers are freezing.",
    };

    private static readonly string[] PlayerStorm =
    {
        "Storm's rolling in!", "Thunder! Best keep moving.", "This storm's going to be nasty.",
        "The sky's about to split.", "Not a good day to be outside.",
    };

    private static readonly string[] PlayerThunder =
    {
        "That was close!", "Lightning! Move!", "Nowhere's safe in this storm!",
        "My ears are ringing!", "The thunder shook my bones!",
    };

    private static readonly string[] LandingLines =
    {
        "Let's do this!", "Down we go!", "Time to dive!", "Alright, let's get to work.",
        "Let's find something worth digging up.", "Here we go again.",
    };

    private static float _thunderAt;

    private string[] _chatter;
    private string[] _hungry;
    private string[] _starving;
    private string[] _moans;
    private string[] _painedMoans;
    private string[] _needHeal;
    private string[] _needShield;
    private string[] _needWeapon;
    private string[] _needAmmo;
    private string[] _needTorch;
    private float _chatterAt;
    private float _hurtAt;
    private float _hungerAt;
    private float _needAt;
    private int _needIndex;
    private int _hungerBand;
    private int _lastHealth;
    private WeatherPhenomena _weather;
    private float _weatherAt;

    public BarkModule()
    {
        updateMode = UpdateMode.Everyone;
    }

    public override void Initialize()
    {
        switch (Info)
        {
            case PlayerInfo:
                _chatter = PlayerChatter;
                _hungry = PlayerHungry;
                _starving = PlayerStarving;
                _moans = PlayerMoans;
                _painedMoans = PlayerPainedMoans;
                _needHeal = PlayerNeedsHeal;
                _needShield = PlayerNeedsShield;
                _needWeapon = PlayerNeedsWeapon;
                _needAmmo = PlayerNeedsAmmo;
                _needTorch = PlayerNeedsTorch;
                break;
            default: // A friendly NPC takes no damage from a friendly hit, only a shove.
                _chatter = NpcChatter;
                _moans = NpcShoved;
                _painedMoans = NpcShoved;
                break;
        }
        _chatterAt = Time.time + Random.Range(45f, 90f);
        _needAt = Time.time + Random.Range(15f, 30f);
        _lastHealth = Info.Health;
        _weather = Weather.Current;
    }

    public override void Update()
    {
        if (Info.Destroyed) return;

        if (Time.time >= _chatterAt)
        {
            _chatterAt = Time.time + Random.Range(45f, 90f);
            Say(Info is PlayerInfo && World.IsHub ? HubChatter : _chatter);
        }

        if (Info.Health < _lastHealth) OnHurt();
        _lastHealth = Info.Health;

        if (Info is not PlayerInfo player) return;
        UpdateWeather();
        UpdateHunger(player);
        if (player.controllerId == -1 && Main.PlayerInfo != player) UpdateNeeds(player);
    }

    private void UpdateWeather()
    {
        if (World.IsHub || Weather.Current == _weather) return;
        _weather = Weather.Current;
        if (Time.time < _weatherAt) return;
        string[] pool = Weather.Lightning ? PlayerStorm
            : Weather.Wind ? PlayerWindy
            : Weather.Snow ? PlayerSnow
            : Weather.Rain ? PlayerRain
            : null;
        if (pool == null) return;
        _weatherAt = Time.time + WeatherCooldown;
        Say(pool);
    }

    public static void Thunder()
    {
        if (Time.time < _thunderAt) return;
        _thunderAt = Time.time + ThunderCooldown;
        Notify(PlayerThunder[Random.Range(0, PlayerThunder.Length)], WarnColor);
    }

    public static void OnLanding() =>
        Notify(LandingLines[Random.Range(0, LandingLines.Length)], WarnColor);

    public static void QuotaMet() =>
        Notify(QuotaMetLines[Random.Range(0, QuotaMetLines.Length)], WarnColor);

    public static void QuotaFailed() =>
        Notify(QuotaFailedLines[Random.Range(0, QuotaFailedLines.Length)], SiegeWarnColor);

    private void UpdateNeeds(PlayerInfo player)
    {
        if (World.IsHub || Time.time < _needAt) return;

        string[] need = player.IsLowHealth && !CarriesHeal(player) ? _needHeal : NextNeed(player);
        if (need == null) return;

        _needAt = Time.time + NeedCooldown;
        Say(need);
    }

    private string[] NextNeed(PlayerInfo player)
    {
        for (int i = 0; i < 4; i++)
        {
            _needIndex = (_needIndex + 1) & 3;
            string[] need = _needIndex switch
            {
                0 => Guard.Max(player.Storage) <= 0 ? _needShield : null,
                1 => CarriesGunWithoutAmmo(player) ? _needAmmo : null,
                2 => player.Storage.HasWeapon() ? null : _needWeapon,
                _ => Environment.IsNightTime && !Torch.IsLit(player.Equipment) ? _needTorch : null,
            };
            if (need != null) return need;
        }
        return null;
    }

    private static bool CarriesHeal(PlayerInfo player) =>
        player.Storage.List.Exists(slot => slot is { Stack: > 0 } && slot.Info.HealValue > 0);

    private static bool CarriesGunWithoutAmmo(PlayerInfo player) =>
        player.Storage.List.Exists(slot => slot is { Stack: > 0 } && AmmoRegistry.IsGun(slot.ID) &&
                                           !AmmoRegistry.CanPay(slot.ID, slot.Info.ProjectileInfo, player.Storage));

    /// <summary>Called when this entity takes real damage, or (for an NPC) is shoved by a
    /// friendly hit.</summary>
    public void OnHurt()
    {
        if (Time.time < _hurtAt) return;
        _hurtAt = Time.time + HurtCooldown;
        Say(Info.Health * 4 <= Info.HealthMax ? _painedMoans : _moans);
    }

    private void UpdateHunger(PlayerInfo player)
    {
        int band = player.Hunger <= 0 ? 2 : player.Hunger < player.HungerMax * HungryFraction ? 1 : 0;
        if (band == 0)
        {
            _hungerBand = 0;
            return;
        }

        bool escalated = band > _hungerBand;
        if (!escalated && Time.time < _hungerAt) return;
        _hungerAt = Time.time + HungerCooldown;
        _hungerBand = band;
        Say(band == 2 ? _starving : _hungry);
    }

    private void Say(string[] pool) => Say(pool[Random.Range(0, pool.Length)]);

    public void OnWeaponBroke() => Say(WeaponBrokeLines[Random.Range(0, WeaponBrokeLines.Length)]);

    public void OnArmorEquipped() => Say(ArmorLines[Random.Range(0, ArmorLines.Length)]);

    public void OnConsume() => Say(ConsumeLines[Random.Range(0, ConsumeLines.Length)]);

    public void Say(string line) => FloatingText.Say(Info, line);

    public void Say(string line, Color color) => FloatingText.Say(Info, line, color);

    public static void Notify(string line, Color color) =>
        Main.PlayerInfo?.Machine?.GetModule<BarkModule>()?.Say(line, color);

    public static void Warn(string line) => Notify(line, WarnColor);

    public static void Alarm(string line) => Notify(line, SiegeWarnColor);
}
