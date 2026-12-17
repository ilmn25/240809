using UnityEngine;

public class WorkbenchMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.Desk, 500, SfxID.HitStone, SfxID.HitStone);
    }
}
public class AnvilMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.Anvil, 500, SfxID.HitStone, SfxID.HitStone);
    }
}

public class FieldStationMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.FieldStation, 500, SfxID.HitStone, SfxID.HitStone);
    }
}

public class ConstructionStationMachine: StructureMachine, IActionSecondaryInteract
{
    public const float ZoneRadius = 10f;

    public static Info CreateInfo()
    {
        return new StructureInfo
        {
            Health = 500,
            Loot = ID.ConstructionStation,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            operationType = OperationType.Chopping,
        };
    }

    private StructureInfo Structure => (StructureInfo)Info;

    public void OnActionSecondary(Info info)
    {
        if (ConstructionPalette.IsOpenFor(this))
        {
            ConstructionPalette.Leave();
            return;
        }
        SetActive(true);
        Audio.PlaySFX(SfxID.Item, transform.position);
        SwingFromInteraction();
        ConstructionPalette.Open(this);
    }

    public void SetActive(bool active)
    {
        if (Structure.GlowOn == active) return;
        Structure.GlowOn = active;
        LampSync.Toggle(this, Structure);
    }

    private static float _lastWarnTime = -999f;

    public static void WarnRequired()
    {
        if (Time.time - _lastWarnTime < 2f) return;
        _lastWarnTime = Time.time;
        BarkModule.Notify("I need an active construction station nearby.", BarkModule.WarnColor);
    }

    public static bool Covers(Vector3Int cell)
    {
        Vector3 center = new(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
        foreach (Info info in Info.Dictionary.Values)
        {
            if (info.id != ID.ConstructionStation || info.Destroyed ||
                info is not StructureInfo { GlowOn: true }) continue;
            float dx = info.position.x - center.x;
            float dz = info.position.z - center.z;
            if (dx * dx + dz * dz <= ZoneRadius * ZoneRadius) return true;
        }
        return false;
    }
}
