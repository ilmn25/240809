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
        "Improper use of collection bell",
        "Employee curiosity",
        "Unapproved heroism",
        "Equipment failure",
        "Refusal to extract",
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
        Destination destination = Destinations.All[Random.Range(0, Destinations.All.Length)];
        string fate = Fates[Random.Range(0, Fates.Length)];
        string cause = Causes[Random.Range(0, Causes.Length)];
        string remark = Remarks[Random.Range(0, Remarks.Length)];

        return new[]
        {
            $"ARCHIVED DIVE RECORD // {Random.Range(1000, 10000)}",
            $"Destination: {destination.Name}\nCrew: [REDACTED]\nDuration: [REDACTED]\nMax depth: [REDACTED]",
            $"Outcome: {fate}\nSalvage recovered: [REDACTED]\nCause code: {cause}",
            remark,
        };
    }

    public static string[] GenerateRun(int days, int progress, int quota, int credit) => new[]
    {
        $"ARCHIVED DIVE RECORD // {Random.Range(1000, 10000)}",
        $"Days survived: {days}\nQuota: {progress}/{quota}\nCredit: {Trade.Format(credit)}",
        "Outcome: Quota unmet. The company is done with you.",
        "The quota was not met. The record has been archived.",
    };
}
