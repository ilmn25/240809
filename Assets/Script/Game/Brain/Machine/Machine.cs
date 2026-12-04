using System;
using System.Collections.Generic;
using UnityEngine;
 
public abstract class Machine : MonoBehaviour
{  
    protected readonly List<Module> Modules = new List<Module>();
    protected readonly List<State> States = new List<State>();
    private readonly Dictionary<Type, Module> _moduleCache = new Dictionary<Type, Module>();
    protected State StateCurrent = State.DefaultState;
    protected State StatePrevious = State.DefaultState; 
    
    public virtual void OnStart() {}
    public virtual void OnUpdate() {}
 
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
    
    public T GetState<T>() where T : State
    {
        for (int i = 0; i < States.Count; i++)
            if (States[i] is T state) return state;
        return null;
    }
    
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
        _moduleCache.Clear();
        return module;
    }

    public T GetModule<T>() where T : Module
    {
        if (_moduleCache.TryGetValue(typeof(T), out Module cached)) return (T)cached;
        for (int i = 0; i < Modules.Count; i++)
        {
            if (Modules[i] is T match)
            {
                _moduleCache[typeof(T)] = match;
                return match;
            }
        }
        _moduleCache[typeof(T)] = null;
        return null;
    }

    protected void ClearModules()
    {
        for (int i = 0; i < Modules.Count; i++)
            Modules[i].Terminate();
        Modules.Clear();
        _moduleCache.Clear();
    }
 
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