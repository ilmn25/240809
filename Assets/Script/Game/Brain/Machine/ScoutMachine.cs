 
using UnityEngine; 

public class ScoutMachine : GroundMobMachine
{   
    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 12,
            SpeedGround = 4,
            DistAttack = 18,
        }; 
    }
    private int _ammo;
    protected virtual int AmmoMax => 5;
    protected virtual float KeepAwayRange => 6f;

    /// <summary>The ranged weapon this scout carries. Guards draw a heavier bow.</summary>
    protected virtual ID RangedWeapon => ID.Pistol;

    public override void OnStart()
    {
        _ammo = AmmoMax;  
        base.OnStart();
        
        AddState(new MobIdle());
        AddState(new MobChaseAim());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobAttackReload());
        AddState(new MobAttackShoot());
        AddState(new EquipSelectState()); 
        if (GetState<MobEvade>() == null) AddState(new MobEvade());
        Info.SetEquipment(new ItemSlot(RangedWeapon));
    }

    public override void OnUpdate()
    {
        UpdateAggro();

        if (IsCurrentState<DefaultState>())
        {
            // Spitter: back off when the target closes in, then resume shooting.
            if (Info.Target != null &&
                Vector3.Distance(Info.Target.position, transform.position) < KeepAwayRange)
            {
                SetState<MobEvade>();
                return;
            }

            if (Info.Target != null)
            {
                if (InRangeAndVisible())
                {
                    if (_ammo != 0)
                    {
                        _ammo--;
                        Info.AimPosition = Info.Target.position + 0.3f * Vector3.up;
                        Attack();
                    }
                    else
                    {
                        SetState<MobAttackReload>();
                        _ammo = AmmoMax;
                    }
                }
                else if (Info.PathingStatus == PathingStatus.Stuck)
                {
                    SetState<MobRoam>();
                }
                else
                {
                    SetState<MobChaseAim>();
                }
            }
            else
            {
                if (Random.value > 0.5f)
                    SetState<MobRoam>();
                else
                    SetState<MobIdle>();
            }


            bool InRangeAndVisible()
            {
                Vector3 origin = transform.position + Vector3.up * 0.3f;
                float distance = Vector3.Distance(origin, Info.Target.position);

                if (distance > Info.DistAttack) return false;

                if (Physics.Raycast(origin, (Info.Target.position - origin).normalized,
                        out RaycastHit hit, distance, Main.MaskMap))
                {
                    return hit.distance >= distance - 0.2f;
                }

                return true;
            }
        }
    }
} 