using UnityEngine;

public class DelverMachine : PlayerMachine
{
    public int ExpireWave;

    public bool IsContract => ExpireWave > 0;

    public static new Info CreateInfo()
    {
        PlayerInfo player = (PlayerInfo)PlayerMachine.CreateInfo();
        player.IsDelver = true;
        return player;
    }

    public static DelverMachine Spawn(Vector3 position, ID charSprite = ID.Null, bool persist = true,
        int contractWaves = 0, ID startingWeapon = ID.Null)
    {
        PlayerInfo delver = (PlayerInfo)Entity.CreateInfo(ID.Delver, position);
        if (charSprite != ID.Null) delver.CharSprite = charSprite;
        if (startingWeapon != ID.Null) delver.Storage.CreateAndAddItem(startingWeapon);

        delver.CantLoot = contractWaves > 0;
        if (persist) Save.Inst.players.Add(delver);

        DelverMachine machine = (DelverMachine)Entity.SpawnFromInfo(delver, false);
        machine.ExpireWave = contractWaves > 0 ? Raid.Wave + contractWaves : 0;
        return machine;
    }

    public override void OnUpdate()
    {
        if (IsContract && Raid.Wave >= ExpireWave)
        {
            bool controlled = Main.PlayerInfo == Info;
            if (Save.Inst != null) Save.Inst.RemovePlayer(Info);
            Info.Destroy();
            Unload();
            if (controlled) Control.SetNextPlayer();
            return;
        }

        if (Main.PlayerInfo == Info || PlayerSync.IsClaimedByRemoteClient(Info.uid))
        {
            base.OnUpdate();
            return;
        }

        Info.position = transform.position;
        UpdateAllyBrain();
    }
}
