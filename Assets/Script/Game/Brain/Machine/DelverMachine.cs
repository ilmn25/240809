using UnityEngine;

public class DelverMachine : PlayerMachine
{
    public int ExpireDay;

    public bool IsContract => ExpireDay > 0;

    private bool ContractExpired => IsContract && Save.Inst != null && Save.Inst.day >= ExpireDay;

    public static new Info CreateInfo()
    {
        PlayerInfo player = (PlayerInfo)PlayerMachine.CreateInfo();
        player.IsDelver = true;
        return player;
    }

    public static DelverMachine Spawn(Vector3 position, ID charSprite = ID.Null, bool persist = true,
        int contractDays = 0, ID startingWeapon = ID.Null)
    {
        PlayerInfo delver = (PlayerInfo)Entity.CreateInfo(ID.Delver, position);
        if (charSprite != ID.Null) delver.CharSprite = charSprite;
        if (startingWeapon != ID.Null) delver.Storage.CreateAndAddItem(startingWeapon);

        delver.CantLoot = contractDays > 0;
        if (persist) Save.Inst.players.Add(delver);

        DelverMachine machine = (DelverMachine)Entity.SpawnFromInfo(delver, false);
        machine.ExpireDay = contractDays > 0 && Save.Inst != null ? Save.Inst.day + contractDays : 0;
        return machine;
    }

    public override void OnUpdate()
    {
        if (ContractExpired)
        {
            if (Save.Inst != null) Save.Inst.RemovePlayer(Info);
            Info.Destroy();
            Unload();
            return;
        }

        if (PlayerSync.IsClaimedByRemoteClient(Info.uid))
        {
            base.OnUpdate();
            return;
        }

        Info.position = transform.position;
        UpdateAllyBrain();
    }
}
