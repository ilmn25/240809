using System.Collections.Generic;
using UnityEngine;

/// <summary>A wagon in the party's train. It stores the loot allies haul in, picks nothing up
/// itself, and trails whatever is ahead of it — the pets for the lead wagon, the wagon in
/// front for the rest. The pets by the lead wagon pull together, each hauling one wagon at
/// full speed; past that the train crawls. What a wagon holds only adds drag — it never stops
/// the train, and a hitched train always moves.</summary>
public class CarriageMachine : GroundMobMachine, IActionSecondaryInteract
{
    private const float HitchRange = 24f;
    private const float Spacing = 1.7f;
    private const float HitchInterval = 1f;
    private const float FullWagonDrag = 1.5f;
    private const float MinDrag = 0.5f;
    private const float RopeHeight = 0.45f;
    private const int StorageSlots = 18;

    /// <summary>The wagon ahead of this one, or null when this wagon leads the train.</summary>
    public CarriageMachine Front;

    /// <summary>The pet hauling this train, or null while nothing is hitched to it.</summary>
    public Info Puller;

    private float _nextHitch;
    private float _nextPull;
    private readonly List<LineRenderer> _ropes = new();
    private readonly List<PetMachine> _yoke = new();

    /// <summary>A full wagon drags the train harder, but only the number of wagons can
    /// bring it to a halt.</summary>
    private float Load => IsFull ? FullWagonDrag : 1f;

    /// <summary>Whether every slot of this wagon holds something.</summary>
    private bool IsFull
    {
        get
        {
            foreach (ItemSlot slot in ((CarriageInfo)Info).Storage.List)
                if (slot.isEmpty()) return false;
            return true;
        }
    }

    private static int TrainLengthOf(Info puller)
    {
        if (puller == null) return 0;

        int count = 0;
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
            if (entity is CarriageMachine carriage && carriage.Puller == puller)
                count++;
        return count;
    }

    public static Info CreateInfo()
    {
        return new CarriageInfo
        {
            HealthMax = 120,
            SpeedGround = 5,
            SpeedAir = 5,
            DistAttack = 2,
            Storage = new Storage(StorageSlots),
        };
    }

    /// <summary>Refreshes the yoke and hands every pet there its share of the drag: the pets
    /// by the lead wagon pull together, each hauling one wagon at full speed, and full wagons
    /// add a further drag. One pass a second from the lead wagon, so pets never rescan the
    /// world on their own frames.</summary>
    private void RefreshPull()
    {
        if (Time.time < _nextPull) return;
        _nextPull = Time.time + HitchInterval;

        _yoke.Clear();
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
        {
            if (entity is not PetMachine pet) continue;
            if ((pet.transform.position - transform.position).sqrMagnitude > HitchRange * HitchRange) continue;
            _yoke.Add(pet);
        }

        if (Puller == null) return;

        float capacity = 0f;
        foreach (PetMachine pet in _yoke) capacity += pet.PullPower;

        int wagons = 0;
        float load = 0f;
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
        {
            if (entity is not CarriageMachine carriage || carriage.Puller != Puller) continue;
            wagons++;
            load += carriage.Load;
        }

        float crawl = wagons > capacity ? capacity / wagons : 1f;
        float multiplier = crawl * Mathf.Clamp(capacity / load, MinDrag, 1f);
        foreach (PetMachine pet in _yoke) pet.SetPull(multiplier);
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobChase());
        AddState(new MobHit());
        AddState(new InContainerState { Storage = ((CarriageInfo)Info).Storage });
    }

    public void OnActionSecondary(Info info)
    {
        SayHaulStatus();
        if (IsCurrentState<InContainerState>()) SetState<DefaultState>();
        else SetState<InContainerState>();
    }

    /// <summary>Tells the player why the wagon isn't keeping up when they open it.</summary>
    private void SayHaulStatus()
    {
        float capacity = 0f;
        int wagons = 0;
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
        {
            float sqr = (entity.transform.position - transform.position).sqrMagnitude;
            if (sqr > HitchRange * HitchRange) continue;
            if (entity is PetMachine pet) capacity += pet.PullPower;
            else if (entity is CarriageMachine) wagons++;
        }

        if (capacity <= 0f)
            FloatingText.Say(Info, "Need a pet to pull this.", BarkModule.WarnColor);
        else if (wagons > capacity)
            FloatingText.Say(Info, "Too heavy — it's crawling.", BarkModule.WarnColor);
        else if (IsFull)
            FloatingText.Say(Info, "Laden — it's dragging.", BarkModule.WarnColor);
        else
            FloatingText.Say(Info, "Hauling fine.");
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        if (Front == null) RefreshPull();
        UpdateRopes();
    }

    /// <summary>Draws a hauling line to whatever is ahead: every pet at the yoke for the lead
    /// wagon, the wagon in front for all the rest.</summary>
    private void UpdateRopes()
    {
        int used = 0;
        if (Front != null)
            used = DrawRope(used, Front.transform);
        else
            foreach (PetMachine pet in _yoke)
                used = DrawRope(used, pet.transform);

        for (int i = used; i < _ropes.Count; i++)
            _ropes[i].enabled = false;
    }

    private int DrawRope(int index, Transform to)
    {
        if (index == _ropes.Count) _ropes.Add(NewRope());
        LineRenderer rope = _ropes[index];
        rope.enabled = true;
        rope.SetPosition(0, transform.position + Vector3.up * RopeHeight);
        rope.SetPosition(1, to.position + Vector3.up * RopeHeight);
        return index + 1;
    }

    private LineRenderer NewRope()
    {
        GameObject rope = new GameObject("Rope");
        rope.transform.SetParent(transform, false);
        LineRenderer line = rope.AddComponent<LineRenderer>();
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = line.endColor = Helper.GetColor(90, 66, 39);
        line.startWidth = line.endWidth = 0.08f;
        line.positionCount = 2;
        line.enabled = false;
        return line;
    }

    public override void OnUpdate()
    {
        if (IsInteracting || IsCurrentState<MobHit>()) return;

        RefreshHitch();

        var lead = Front != null ? Front.Info : Puller;
        if (lead == null || lead.Destroyed)
        {
            Halt();
            return;
        }

        if (Helper.SquaredDistance(lead.position, transform.position) <= Spacing * Spacing)
        {
            Halt();
            return;
        }

        // Match the pace of the wagon (or pet) ahead so the train moves as one.
        Info.SpeedGround = lead is DynamicInfo moving ? Mathf.Max(moving.SpeedCurrent, 2f) : 2f;
        Info.Target = lead;
        Info.ActionType = IActionType.Follow;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    private void Halt()
    {
        if (IsCurrentState<MobChase>()) Info.CancelTarget();
        else Info.Direction = Vector3.zero;
    }

    /// <summary>Keeps the train order: the lead wagon hitches to the nearest pet and every
    /// other wagon behind the nearest wagon already in the train. A train only takes as many
    /// wagons as its pets can pull, so a hitched wagon can always move. The order holds while
    /// what is ahead survives, so wagons never steal each other's place.</summary>
    private void RefreshHitch()
    {
        if (Time.time < _nextHitch) return;
        _nextHitch = Time.time + HitchInterval;

        if (Puller is { Destroyed: false } && (Front == null || Front.Info is { Destroyed: false })) return;

        CarriageMachine front = null;
        PetMachine pet = null;
        float frontSqr = HitchRange * HitchRange;
        float petSqr = HitchRange * HitchRange;
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
        {
            if (entity == this) continue;

            float sqr = (entity.transform.position - transform.position).sqrMagnitude;
            if (entity is CarriageMachine { Puller: not null } other)
            {
                if (sqr >= frontSqr || !HasSpareCapacity(other.Puller, other.transform.position)) continue;
                frontSqr = sqr;
                front = other;
            }
            else if (entity is PetMachine candidatePet && sqr < petSqr &&
                     HasSpareCapacity(candidatePet.Info, candidatePet.transform.position))
            {
                petSqr = sqr;
                pet = candidatePet;
            }
        }

        Front = front;
        Puller = front != null ? front.Puller : pet?.Info;
    }

    /// <summary>Whether the pets by <paramref name="point"/> can pull one more wagon.</summary>
    private static bool HasSpareCapacity(Info puller, Vector3 point)
    {
        float capacity = 0f;
        foreach (EntityMachine entity in EntityDynamicLoad.ActiveEntities)
        {
            if (entity is not PetMachine pet) continue;
            if ((pet.transform.position - point).sqrMagnitude > HitchRange * HitchRange) continue;
            capacity += pet.PullPower;
        }
        return TrainLengthOf(puller) < capacity;
    }
}

