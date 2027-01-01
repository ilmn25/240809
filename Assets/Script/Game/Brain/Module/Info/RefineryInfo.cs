using System;

/// <summary>Smelts relics down into credit. Drop a relic into its storage and it melts it
/// down, paying out the relic's worth after a short time.</summary>
[Serializable]
public class RefineryInfo : ConverterInfo
{
    /// <summary>Relics the refinery melts down, paid out at the relic's worth.</summary>
    private static readonly ID[] Accepted =
    {
        ID.PetrifiedDelver, ID.ThousandMenWedge, ID.StarCompass, ID.UnheardBell,
        ID.SunSphere, ID.BlazeReap,
    };

    protected override bool Accepts(ID input) => Array.IndexOf(Accepted, input) >= 0;

    protected override void PayOut(ID input) => Trade.Give(Trade.Worth(input));
}
