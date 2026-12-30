using UnityEngine;

public abstract class CraftingMachine: StructureMachine, IActionSecondaryInteract
{ 
    /// <summary>Machines whose light shines only while they are actively crafting (furnace, campfire, smelter, ...).</summary>
    protected virtual bool GlowsWhenCrafting => false;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new InCraftState());

        CraftInfo info = (CraftInfo)Info;
        if (GlowsWhenCrafting)
            SetPointLight(info.IsConverting());

        StartEmitConvertParticles(info.IsConverting);
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Info is CraftInfo craft)
            UpdateConvertVisuals(craft.IsConverting(), GlowsWhenCrafting);
    }

    public void OnActionSecondary(Info info)
    {
        if (IsCurrentState<DefaultState>())
        {
            SetState<InCraftState>();
        }
        else 
            SetState<DefaultState>();
        SwingFromInteraction();
    }
}
public class ToolbenchMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.Workbench, 500, SfxID.HitStone, SfxID.HitStone);
    }
}

public class CarpenterWorkbenchMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.CarpenterWorkbench, 500, SfxID.HitStone, SfxID.HitStone);
    }
}

public class LoomMachine: CraftingMachine
{
    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.Loom, 500, SfxID.HitStone, SfxID.HitStone);
    }
}