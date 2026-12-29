using System;
using UnityEngine;

public interface ISpawnSwing
{
    void SwingIntoPlace();
}

public abstract class EntityMachine : Machine, IInfoProvider
{ 
    public Info Info { get; private set; }
    public Entity Entity;
    private bool _initialSetup = false;   

    public virtual void OnSetup() {}
    
    public void Initialize(Info info) { 
        Info = info;
        ClearModules();
        States.Clear();
        StateCurrent = State.DefaultState;
        StatePrevious = State.DefaultState;
        AddModule(info);
        AddModule(new StatusEffectModule());
        AddModule(new FlammableModule());
        if (info is PlayerInfo or DynamicInfo { IsNPC: true })
            AddModule(new BarkModule());
        if (info is EnemyInfo && MobBarkModule.TryCreate(info.id, out MobBarkModule mobBark))
            AddModule(mobBark);
        // Track by uid so the server can find and destroy entities (e.g. client pickup relay).
        if (string.IsNullOrEmpty(info.uid))
            info.uid = Guid.NewGuid().ToString("N");
        Info.Dictionary[info.uid] = info;
        if (!_initialSetup)
        { 
            _initialSetup = true;
            Entity = Entity.Dictionary[info.id]; 
            gameObject.layer = Entity.Collision;
            if (Entity.Bounds != Vector3Int.zero)
            {
                BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
                boxCollider.center = new Vector3(0, Entity.Bounds.y / 2, 0); 
                boxCollider.size = Entity.Bounds; 
            } 
            OnSetup();
        }  
        StartInternal();
    } 
      
    public virtual void Unload()
    { 
        // Update stops once the object is parked in the pool, so a state that owns an open
        // menu has to release it now — otherwise the window stays bound to this entity
        // (e.g. a station's crafting menu still usable from across the map).
        StateCurrent?.OnExitState();
        StateCurrent = State.DefaultState;
        StatePrevious = State.DefaultState;

        Info.Dictionary.Remove(Info.uid);
        Info.Machine = null;
        if (Entity.StaticLoad)
        {
            Info.IsInRenderRange = false;
            EntityStaticLoad.ForgetEntity(this, Entity);
        } 
        else if (Info is ItemInfo)
            EntityItemLoad.ForgetEntity(this);
        else
            EntityDynamicLoad.ForgetEntity(this);
        ClearModules();
        ObjectPool.ReturnObject(gameObject); 
    }

    public override void Update()
    {
        if (Info == null) return;

        // Host runs AI/pathfinding for all entities; client only for entities it controls
        if (Helper.IsHost() || Info.IsOwner())
        {
            OnUpdate();
            RunForMode(Module.UpdateMode.OwnerOnly);
        }
        if (Info.Destroyed) Despawn();
    }

    public void Despawn()
    {
        if (Info is ItemInfo)
            ItemSync.BroadcastUnload(Info);
        else
            EntitySync.BroadcastEntityUnload(Info);
        Unload();
    }

    public virtual void Attack() { }
}

