using UnityEngine;

public class BarkModule : DynamicModule
{
    public static readonly Color WarnColor = Color.white;
    public static readonly Color NpcWarnColor = new Color(0.55f, 0.9f, 1f);
    public static readonly Color RaidWarnColor = new Color(1f, 0.35f, 0.3f);

    private const float HungryFraction = 0.35f;
    private const float HurtCooldown = 8f;
    private const float HungerCooldown = 20f;

    private static readonly string[] PlayerChatter =
    {
        "What a miserable place.", "I should keep moving.", "Wonder what's over that hill.",
        "Quiet... too quiet.", "My feet are killing me.", "Nothing but mud and misery.",
    };

    private static readonly string[] PlayerHungry =
    {
        "I'm getting hungry.", "My stomach is growling.", "I could eat a whole boar.", "Food. Need food.",
    };

    private static readonly string[] PlayerStarving =
    {
        "I'm starving!", "I'm going to die of hunger!", "So hungry I could scream.", "Please... anything edible.",
    };

    // A hurt player just moans; complaints are for NPCs taking a friendly hit.
    private static readonly string[] PlayerMoans = { "Agh...", "Ngh!", "Ugh...", "Gah!" };
    private static readonly string[] PlayerPainedMoans = { "Nnngh...", "Agh...", "*pained groan*", "Hnngh..." };

    private static readonly string[] NpcChatter =
    {
        "Fine goods, all of it.", "Business has been slow.", "Mind the mud, friend.",
        "A strange night, isn't it?", "I've seen worse roads.", "Keep your coin close.",
    };

    private static readonly string[] NpcShoved =
    {
        "Hey! Watch it!", "Ow! Ruffian!", "I bruise easily, you know.", "Have some manners!",
    };

    private static readonly string[] PetChatter = { "Woof.", "*sniff sniff*", "*tail wag*", "Yip!" };
    private static readonly string[] PetYelps = { "Yelp!", "Whine!", "*scampers away*" };
    private static readonly string[] PetWhimpers = { "*weak whimper*", "*whimpers softly*" };

    private static readonly string[] WeaponBrokeLines =
    {
        "My weapon broke!", "It snapped!", "Damn, it broke!", "I'm unarmed!", "Not again...",
    };

    private static readonly string[] ArmorLines =
    {
        "Guard up.", "Feels sturdier.", "Armor on.", "I can take a hit now.",
    };

    private static readonly string[] ConsumeLines =
    {
        "Mmh, good.", "That hits the spot.", "Better.", "Tasty.", "Ah, that's better.",
    };

    private string[] _chatter;
    private string[] _hungry;
    private string[] _starving;
    private string[] _moans;
    private string[] _painedMoans;
    private float _chatterAt;
    private float _hurtAt;
    private float _hungerAt;
    private int _hungerBand;
    private int _lastHealth;

    public BarkModule()
    {
        updateMode = UpdateMode.Everyone;
    }

    public override void Initialize()
    {
        switch (Info)
        {
            case PlayerInfo { IsPet: true }:
                _chatter = PetChatter;
                _moans = PetYelps;
                _painedMoans = PetWhimpers;
                break;
            case PlayerInfo:
                _chatter = PlayerChatter;
                _hungry = PlayerHungry;
                _starving = PlayerStarving;
                _moans = PlayerMoans;
                _painedMoans = PlayerPainedMoans;
                break;
            default: // A friendly NPC takes no damage from a friendly hit, only a shove.
                _chatter = NpcChatter;
                _moans = NpcShoved;
                _painedMoans = NpcShoved;
                break;
        }
        _chatterAt = Time.time + Random.Range(45f, 90f);
        _lastHealth = Info.Health;
    }

    public override void Update()
    {
        if (Info.Destroyed) return;

        if (Time.time >= _chatterAt)
        {
            _chatterAt = Time.time + Random.Range(45f, 90f);
            Say(_chatter);
        }

        if (Info.Health < _lastHealth) OnHurt();
        _lastHealth = Info.Health;

        if (Info is PlayerInfo { IsPet: false } player) UpdateHunger(player);
    }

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
        if (band == _hungerBand) return;

        if (band < _hungerBand)
        {
            _hungerBand = band;
            return;
        }

        if (Time.time < _hungerAt) return;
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
}
