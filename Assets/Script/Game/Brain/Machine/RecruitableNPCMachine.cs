using UnityEngine;

public abstract class RecruitableNPCMachine : RecruitmentNPCMachine
{
    protected override void OnRecruited() => JoinParty();

    protected void JoinParty()
    {
        PlayerInfo recruit = (PlayerInfo)Entity.CreateInfo(ID.Player, transform.position);
        recruit.CharSprite = Info.CharSprite;
        if (HealthScale < 1f)
            recruit.HealthMax = Mathf.Max(1, Mathf.RoundToInt(recruit.HealthMax * HealthScale));
        recruit.Storage.CreateAndAddItem(Weapon);

        Save.Inst.players.Add(recruit);
        Entity.SpawnFromInfo(recruit, false);
    }
}
