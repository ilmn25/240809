using System;
using UnityEngine;

[Serializable]
public class OwlStatueInfo : StructureInfo
{
    public override bool IsWorkJob => false;
}

public class OwlStatueMachine : SpawnerStructureMachine, IActionSecondaryInteract
{
    protected override int RespawnDelayDays => 3;

    public static Info CreateInfo()
    {
        return new OwlStatueInfo
        {
            Health = 100,
            Loot = ID.OwlStatue,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            GlowOn = true,
        };
    }

    protected override Color PointLightColor => new Color(0.66f, 0.58f, 0.5f);
    protected override Color SpotLightColor => Helper.GetColor(164, 164, 196);

    private const float GuideLeash = 8f;

    /// <summary>Spawns a new guide in the statue's own cell; it stays leashed to the statue.</summary>
    protected override Info SpawnUnit(int index)
    {
        Info guideInfo = Entity.Spawn(ID.Guide, Vector3Int.FloorToInt(transform.position));
        if (guideInfo != null)
        {
            if (guideInfo.Machine is GuideMachine guide) guide.Home = (StructureInfo)Info;
            GuardModule.Attach(guideInfo, transform.position, GuideLeash);
        }
        return guideInfo;
    }

    public void OnActionSecondary(Info info)
    {
        if (Main.PlayerInfo == null) return;
        PlayerInfo player = Main.PlayerInfo;
        int level = Mathf.Max(1, player.Level);
        Dialogue.Target = new Dialogue
        {
            Text = $"The owl's eyes gleam. Level {level} — {player.Xp}/{Xp.MaxForLevel(level)} XP.",
        };
        Dialogue.Source = null;
        Dialogue.Show(true);
        Audio.PlaySFX(SfxID.Text, transform.position);
    }
}
