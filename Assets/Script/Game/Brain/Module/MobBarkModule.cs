using System.Collections.Generic;
using UnityEngine;

public class MobBarkModule : MobModule
{
    private const float MinInterval = 20f;
    private const float MaxInterval = 45f;

    private static readonly Dictionary<ID, string[]> Lines = new Dictionary<ID, string[]>
    {
        { ID.Bear, new[] { "GRRRAAH!", "rrrgh...", "GROWL" } },
        { ID.Watchdog, new[] { "woof!", "grrr...", "rrruff!" } },
        { ID.Raider, new[] { "Get them!", "Fresh meat!", "Hah!" } },
        { ID.RaiderGuard, new[] { "Hold the line!", "Back off!", "Shield up!" } },
        { ID.Scavenger, new[] { "Mine!", "Heh heh...", "Gimme that!" } },
        { ID.ScavengerArcher, new[] { "Gotcha!", "Stay still!", "Just a taste!" } },
        { ID.Spider, new[] { "tsssk...", "hsssss" } },
        { ID.Viper, new[] { "sSSSSsss...", "hsss..." } },
        { ID.Harpy, new[] { "KREEEE!", "SCREEE!", "krrrah!" } },
        { ID.Rat, new[] { "squeak!", "eek eek!" } },
        { ID.Gnome, new[] { "Hehehe...", "Catch!", "Ooh, shiny!" } },
        { ID.Pigeon, new[] { "coo coo", "coo..." } },
        { ID.Crow, new[] { "caw caw!", "caw!" } },
        { ID.Cultist, new[] { "The deep hungers...", "Rise, my children.", "They come..." } },
        { ID.Congregant, new[] { "RRAAAGH!", "Burn, sinner!", "Repent!" } },
        { ID.Acolyte, new[] { "The flame judges!", "Kneel!", "Purge them!" } },
        { ID.Heretic, new[] { "Slit their throats.", "Shh... quiet.", "Now!" } },
        { ID.Vampire, new[] { "Delicious...", "Come closer, darling.", "hsss..." } },
        { ID.Lich, new[] { "Kneel.", "Your bones will serve me.", "Die, mortal." } },
        { ID.Cyclops, new[] { "RAAAAGH!", "GRRRUUUH!", "RRRAAAGH!" } },
        { ID.Thrall, new[] { "urrrgh...", "hhhhnn...", "grrr..." } },
        { ID.Risen, new[] { "...riiiise...", "hrrrgh...", "urrrgh..." } },
        { ID.Undead, new[] { "uuurgh...", "krrrgh...", "hurrrh..." } },
    };

    private readonly string[] _lines;
    private float _nextBarkTime;

    public static bool TryCreate(ID id, out MobBarkModule module)
    {
        if (!Lines.TryGetValue(id, out string[] lines))
        {
            module = null;
            return false;
        }

        module = new MobBarkModule(lines);
        return true;
    }

    private MobBarkModule(string[] lines)
    {
        _lines = lines;
    }

    public override void Initialize()
    {
        _nextBarkTime = Time.time + Random.Range(MinInterval, MaxInterval);
    }

    public override void Update()
    {
        if (Time.time < _nextBarkTime) return;

        _nextBarkTime = Time.time + Random.Range(MinInterval, MaxInterval);
        if (Info.Health <= 0) return;

        FloatingText.Say(Info, _lines[Random.Range(0, _lines.Length)]);
    }
}
