using UnityEngine;

public class RenegadeCultistMachine : ContractableNPCMachine
{
    public override string Announce => "A cultist is turning away from the others, looking for a way out...";
    protected override string Greeting => "\"The congregation is... not what I thought. Can I come with you?\"";
    protected override string Backstory => "\"I only joined for the soup. Then they started singing.\"";
    protected override string RecruitText => "\"I know their rites. I can be useful. Please.\"";

    protected override int ContractWaves => 10;
    protected override float HealthScale => 0.7f;

    public static Info CreateInfo()
    {
        PassiveInfo info = PassiveInfo.CreateNpc();
        info.CharSprite = ID.Cultist;
        return info;
    }
}
