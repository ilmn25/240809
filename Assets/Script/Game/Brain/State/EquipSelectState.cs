public class EquipSelectState : MobState
{
    protected virtual string ClipName => "EquipSelect";

    public override void OnEnterState()
    {
        MobAnim.Play(Info.Animator, ClipName);
    }
    
    public override void OnUpdateState()
    {  
        if (MobAnim.IsDone(Info.Animator, ClipName))
        {
            Machine.SetState<DefaultState>();
            MobAnim.Idle(Info.Animator); 
        } 
    }
}

public class MobCraftState : EquipSelectState
{
    protected override string ClipName => "EquipCraft";
}