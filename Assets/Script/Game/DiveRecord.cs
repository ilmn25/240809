using UnityEngine;

public static class DiveRecord
{
    private static readonly string[] Fates =
    {
        "Bell recovered. Crew did not.",
        "Bell lost. Claim closed.",
        "One survivor. Statement deemed unreliable.",
        "Crew returned. Cargo did not.",
        "Crew did not return. Bell returned without them.",
        "Cargo recovered. Crew classified as operating expense.",
        "No survivors. Equipment recovered.",
        "Crew recovered. Cargo classified as lost.",
    };

    private static readonly string[] Causes =
    {
        "Hostile fauna",
        "Darkness",
        "Weather event",
        "Improper use of extraction bell",
        "Employee curiosity",
        "Unapproved heroism",
        "Equipment failure",
        "Refusal to surface",
        "Unknown",
    };

    private static readonly string[] Remarks =
    {
        "Investigation found no company liability.",
        "The crew acted within acceptable loss parameters.",
        "Safety briefing was available upon request.",
        "The company thanks the crew for their service and silence.",
        "Remaining cargo was written off as a training expense.",
        "Inquiries should be directed to the department that no longer exists.",
        "The quota was not met. The record has been archived.",
    };

    public static string[] Generate()
    {
        Moon moon = Moons.All[Random.Range(0, Moons.All.Length)];
        int crew = Random.Range(2, 6);
        int hours = Random.Range(1, 13);
        int minutes = Random.Range(0, 60);
        int depth = Random.Range(80, 900);
        int value = Random.Range(4, 80) * Item.ValueUnit;
        string fate = Fates[Random.Range(0, Fates.Length)];
        string cause = Causes[Random.Range(0, Causes.Length)];
        string remark = Remarks[Random.Range(0, Remarks.Length)];

        return new[]
        {
            $"ARCHIVED DIVE RECORD // {Random.Range(1000, 10000)}",
            $"Moon: {moon.Name}\nCrew: {crew} employees\nDuration: {hours}h {minutes:00}m\nMax depth: {depth} m",
            $"Outcome: {fate}\nSalvage recovered: {Trade.Format(value)}\nCause code: {cause}",
            remark,
        };
    }
}
