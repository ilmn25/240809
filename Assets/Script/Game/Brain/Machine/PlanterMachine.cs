using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public abstract class PlanterMachine : StructureMachine, IActionSecondaryInteract
{
    protected new PlanterInfo Info => GetModule<PlanterInfo>();

    private readonly struct Crop
    {
        public readonly ID Harvest;
        public readonly int Min;
        public readonly int Max;

        public Crop(ID harvest, int min, int max)
        {
            Harvest = harvest;
            Min = min;
            Max = max;
        }
    }

    private static readonly Dictionary<ID, Crop> Crops = new()
    {
        { ID.Acorn, new Crop(ID.Wood, 1, 1) },
        { ID.CornSeed, new Crop(ID.Corn, 2, 4) },
        { ID.PumpkinSeed, new Crop(ID.Pumpkin, 1, 1) },
    };

    private int _visualStage = -1;

    public override void OnStart()
    {
        base.OnStart();
        _visualStage = -1;
        Environment.DayTriggered += OnDay;
        EnsureGrowthSchedule();
        TryGrow(Save.Inst.day);
        RefreshSprite(force: true);
    }

    private void OnDestroy()
    {
        Environment.DayTriggered -= OnDay;
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        RefreshSprite();
    }

    public void OnActionSecondary(Info info)
    {
        if (info is not PlayerInfo playerInfo || playerInfo.Storage == null)
            return;

        if (Info.IsGrown)
        {
            Harvest();
            return;
        }

        if (Info.IsPlanted)
        {
            BarkModule.Warn(Info.IsWatered ? "It will be ready tomorrow." : "This needs water to grow.");
            return;
        }

        if (!TryConsumeSelectedSeed(playerInfo))
        {
            BarkModule.Warn("I can plant a seed in this.");
            return;
        }

        Info.IsPlanted = true;
        Info.IsGrown = false;
        Info.IsWatered = false;
        Info.GrowAtDay = -1;
        RefreshSprite(force: true);
        SwingFromInteraction();
        Particle.Create(transform.position + Vector3.up * 0.4f, Particles.HitDust, false);
        Audio.PlaySFX(SfxID.HitShrub, transform.position);
        PlanterSync.Send(this, Info);
    }

    /// <summary>Whether this planter can currently be watered (planted, not grown, dry).</summary>
    public bool CanWater()
    {
        return Info.IsPlanted && !Info.IsGrown && !Info.IsWatered;
    }

    /// <summary>Water this planter, scheduling growth for tomorrow. True if it was watered.</summary>
    public bool Water()
    {
        if (!CanWater()) return false;
        Info.IsWatered = true;
        Info.GrowAtDay = Save.Inst.day + 1;
        RefreshSprite(force: true);
        SwingFromInteraction();
        Particle.Create(transform.position + Vector3.up * 0.4f, Particles.HitDust, false);
        PlanterSync.Send(this, Info);
        return true;
    }

    protected virtual bool TryConsumeSelectedSeed(PlayerInfo actor)
    {
        if (actor.Storage.List == null || actor.Storage.List.Count == 0)
            return false;

        ItemSlot heldSlot = actor.HeldSlot;

        if (heldSlot is not { Stack: > 0 } || !Crops.TryGetValue(heldSlot.ID, out Crop crop))
            return false;

        heldSlot.Stack--;
        if (heldSlot.Stack <= 0)
            heldSlot.clear();

        Info.HarvestID = crop.Harvest;
        Info.HarvestMin = crop.Min;
        Info.HarvestMax = crop.Max;

        actor.Storage.NotifyChanged();
        return true;
    }

    public virtual void Harvest()
    {
        int amount = Random.Range(Info.HarvestMin, Info.HarvestMax + 1);
        Entity.SpawnItem(Info.HarvestID, transform.position + StructureInfo.DropOffset(), amount: amount, stackOnSpawn: false);
        Audio.PlaySFX(SfxID.Item, transform.position);
        Particle.Create(transform.position + Vector3.up * 0.5f, Particles.HitDust, false);

        Info.IsPlanted = false;
        Info.IsGrown = false;
        Info.IsWatered = false;
        Info.GrowAtDay = -1;
        RefreshSprite(force: true);
        SwingFromInteraction();
        PlanterSync.Send(this, Info);
    }

    public bool ApplyState(bool planted, bool watered, bool grown, ID harvestId, int harvestMin, int harvestMax, int growAtDay)
    {
        bool changed = Info.IsPlanted != planted || Info.IsWatered != watered || Info.IsGrown != grown ||
            Info.HarvestID != harvestId || Info.HarvestMin != harvestMin || Info.HarvestMax != harvestMax ||
            Info.GrowAtDay != growAtDay;
        if (!changed) return false;

        Info.IsPlanted = planted;
        Info.IsWatered = watered;
        Info.IsGrown = grown;
        Info.HarvestID = harvestId;
        Info.HarvestMin = harvestMin;
        Info.HarvestMax = harvestMax;
        Info.GrowAtDay = growAtDay;
        RefreshSprite(force: true);
        return true;
    }

    private void OnDay(int day)
    {
        TryGrow(day);
    }

    private void EnsureGrowthSchedule()
    {
        if (!Info.IsPlanted || Info.IsGrown || !Info.IsWatered)
            return;

        if (Info.GrowAtDay > 0)
            return;

        Info.GrowAtDay = Save.Inst.day + 1;
    }

    private void TryGrow(int day)
    {
        if (!Info.IsPlanted || Info.IsGrown || !Info.IsWatered)
            return;

        if (Info.GrowAtDay <= 0 || day < Info.GrowAtDay)
            return;

        Info.IsGrown = true;
        RefreshSprite(force: true);
        SwingFromInteraction();
        PlanterSync.Send(this, Info);
    }

    private void RefreshSprite(bool force = false)
    {
        int stage = GetStage();
        if (!force && stage == _visualStage)
            return;

        _visualStage = stage;
        switch (stage)
        {
            case 2:
                SetAttachment(Cache.LoadSprite("Sprite/" + Info.HarvestID));
                break;
            case 1:
                SetAttachment(Cache.LoadSprite("Sprite/Seedling"));
                break;
            default:
                SetAttachment(null, false);
                break;
        }
    }

    private int GetStage()
    {
        if (Info.IsGrown)
            return 2;
        if (Info.IsPlanted)
            return 1;
        return 0;
    }
}

public class ImprovisedPlanterMachine : PlanterMachine
{
    public static Info CreateInfo()
    {
        return new PlanterInfo()
        {
            Health = 250,
            Loot = ID.ImprovisedPlanter,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            operationType = OperationType.Chopping,
            threshold = 1,
        };
    }
}
