using System.Collections.Generic;
using System.Linq;
using UnityEngine;
 
public abstract class Machine : MonoBehaviour
{  
    protected readonly List<Module> Modules = new List<Module>();
    protected readonly List<State> States = new List<State>();
    protected State StateCurrent = State.DefaultState;
    protected State StatePrevious = State.DefaultState; 
    
    public virtual void OnStart() {}
    public virtual void OnReset() {}
    public virtual void OnUpdate() {}
    public virtual void OnTerminate() {}
 
    public void AddState(State state, bool current = false)
    {
        state.Machine = this;
        States.Add(state);
        state.Initialize();
        if (current)
        {
            StateCurrent = state; 
            StateCurrent.OnEnterState();
            StatePrevious = StateCurrent;
        }
    }
    
    public void SetState<T>() where T : State
    {
        StateCurrent = GetState<T>();
        if (StateCurrent != StatePrevious)
        {
            StateCurrent.OnEnterState();
            StatePrevious.OnExitState();
            StatePrevious = StateCurrent;
        } 
    }
    
    public T GetState<T>() where T : State => States.OfType<T>().FirstOrDefault();
    
    public bool IsCurrentState<T>() where T : State
    {
        return StateCurrent is T;
    }

    public bool IsInteracting => StateCurrent != null && StateCurrent.IsInteraction;
    
    public T AddModule<T>(T module) where T : Module
    {
        module.Machine = this;
        Modules.Add(module);
        module.Initialize();
        return module;
    }
    
    public T GetModule<T>() where T : Module => Modules.OfType<T>().FirstOrDefault();
 
    public void StartInternal()
    { 
        States.Add(State.DefaultState);
        OnStart(); 
    }
    
    public virtual void Update()
    {  
        if (Helper.IsHost())
        {
            OnUpdate();
            RunForMode(Module.UpdateMode.OwnerOnly);
        }
    }

    // Run client-visible (Everyone) modules and states in LateUpdate so network-applied fields are available.
    public virtual void LateUpdate()
    {
        RunForMode(Module.UpdateMode.Everyone);
    }

    protected void RunForMode(Module.UpdateMode mode)
    {
        if (StateCurrent != null && StateCurrent.updateMode == mode)
            StateCurrent.OnUpdateState();

        for (int i = 0; i < Modules.Count; i++)
        {
            if (Modules[i].updateMode == mode)
                Modules[i].Update();
        }
    }
}

public class BasicMachine : Machine
{
    public void Start()
    { 
        StartInternal();
    }
}