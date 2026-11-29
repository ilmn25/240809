using UnityEngine;

public class BarkModule : DynamicModule
{
    private enum Mood { Chatter, Hungry, Starving, Hurt, BadlyHurt }

    private const float HungryFraction = 0.35f;
    private const float HurtCooldown = 8f;
    private const float HungerCooldown = 20f;

    private static readonly string[][] PlayerLines =
    {
        new[] { "What a miserable place.", "I should keep moving.", "Wonder what's over that hill.",
            "Quiet... too quiet.", "My feet are killing me.", "Nothing but mud and misery." },
        new[] { "I'm getting hungry.", "My stomach is growling.", "I could eat a whole boar.", "Food. Need food." },
        new[] { "I'm starving!", "I'm going to die of hunger!", "So hungry I could scream.", "Please... anything edible." },
        new[] { "Ow!", "That hurt!", "Watch it!", "Agh!", "You'll pay for that." },
        new[] { "I'm bleeding out!", "Not much left in me...", "I need help!", "This is bad. Really bad." },
    };

    private static readonly string[][] NpcLines =
    {
        new[] { "Fine goods, all of it.", "Business has been slow.", "Mind the mud, friend.",
            "A strange night, isn't it?", "I've seen worse roads.", "Keep your coin close." },
        new[] { "I could use a meal.", "My belly's empty.", "Any food to spare?" },
        new[] { "I'm wasting away...", "Someone feed me, please." },
        new[] { "Hey! Watch it!", "Ow! Ruffian!", "I bruise easily, you know.", "Have some manners!" },
        new[] { "Help! Somebody!", "I can't take much more!", "I'm done for!" },
    };

    private static readonly string[][] PetLines =
    {
        new[] { "Woof.", "*sniff sniff*", "*tail wag*", "Yip!" },
        new[] { "Whine...", "*stares at your bag*" },
        new[] { "*sad whimper*", "*stares at you desperately*" },
        new[] { "Yelp!", "Whine!", "*scampers away*" },
        new[] { "*weak whimper*", "*whimpers softly*" },
    };

    private static readonly string[] WeaponBrokeLines =
    {
        "My weapon broke!", "It snapped!", "Damn, it broke!", "I'm unarmed!", "Not again...",
    };

    private string[][] _lines;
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
        _lines = Info switch
        {
            PlayerInfo { IsPet: true } => PetLines,
            PlayerInfo => PlayerLines,
            _ => NpcLines,
        };
        _chatterAt = Time.time + Random.Range(45f, 90f);
        _lastHealth = Info.Health;
    }

    public override void Update()
    {
        if (Info.Destroyed) return;

        if (Time.time >= _chatterAt)
        {
            _chatterAt = Time.time + Random.Range(45f, 90f);
            Say(Mood.Chatter);
        }

        if (Info.Health < _lastHealth) OnHurt();
        _lastHealth = Info.Health;

        if (Info is PlayerInfo { IsPet: false } player) UpdateHunger(player);
    }

    public void OnHurt()
    {
        if (Time.time < _hurtAt) return;
        _hurtAt = Time.time + HurtCooldown;
        Say(Info.Health * 4 <= Info.HealthMax ? Mood.BadlyHurt : Mood.Hurt);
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
        Say(band == 2 ? Mood.Starving : Mood.Hungry);
    }

    private void Say(Mood mood)
    {
        string[] pool = _lines[(int)mood];
        Say(pool[Random.Range(0, pool.Length)]);
    }

    public void OnWeaponBroke() => Say(WeaponBrokeLines[Random.Range(0, WeaponBrokeLines.Length)]);

    public void Say(string line) => FloatingText.Say(Info, line);
}
