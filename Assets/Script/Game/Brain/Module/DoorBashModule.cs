using UnityEngine;

public class DoorBashModule : MobModule
{
    private static readonly Collider[] BashBuffer = new Collider[8];
    private const int BashScanCells = 3;
    private const int BashInterval = 20;

    private int _swingCooldown;
    private Info _restoreTarget;
    private StructureInfo _door;
    private Vector3Int _blockCell;
    private bool _hasBlockCell;

    public bool IsBashing => _door != null || _hasBlockCell;

    private int EnemyBashDamage => Mathf.Max(1, Mathf.CeilToInt(Info.HealthMax * 0.05f));

    public override void Update()
    {
        if (!Helper.IsHost()) return;

        if (_door != null)
        {
            UpdateStructureBash();
            return;
        }

        if (_hasBlockCell)
        {
            UpdateBlockBash();
            return;
        }

        if (Info.Target == null) return;
        TryFindBlocker();
    }

    private void UpdateStructureBash()
    {
        bool gone = _door.Destroyed || (_door.Machine is DoorMachine && !IsDoorStillClosed(_door));
        if (gone)
        {
            RestoreTarget();
            return;
        }

        if (Info.Target != _door)
        {
            Info.AcquireTarget(_door);
            Info.PathingStatus = PathingStatus.Pending;
        }

        Info.AimPosition = _door.position;
        if (!IsInAttackRange(_door)) return;

        if (_swingCooldown > 0)
        {
            _swingCooldown--;
            return;
        }
        _swingCooldown = BashInterval;
        _door.ApplyEnvironmentalDamage(EnemyBashDamage, false, Info);
    }

    private void UpdateBlockBash()
    {
        if (Block.GetBlock(World.GetBlock(_blockCell)) == null)
        {
            RestoreTarget();
            return;
        }

        Info.Direction = Vector3.zero;
        Info.PathingStatus = PathingStatus.Pending;

        if (_swingCooldown > 0)
        {
            _swingCooldown--;
            return;
        }
        _swingCooldown = BashInterval;

        if (BlockDamage.Damage(_blockCell, EnemyBashDamage))
        {
            _hasBlockCell = false;
            RestoreTarget();
        }
    }

    private void RestoreTarget()
    {
        Info restore = _restoreTarget;
        _restoreTarget = null;
        _door = null;
        _hasBlockCell = false;
        _swingCooldown = 0;
        if (restore == null || restore.Destroyed) return;

        Info.AcquireTarget(restore);
        Info.PathingStatus = PathingStatus.Pending;
        if (Machine.GetModule<PathingModule>() is { } pathing)
            pathing.SetTarget(PathingTarget.Target);
    }

    private bool TryFindBlocker()
    {
        Vector3 toTarget = Info.Target.position - Machine.transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        if (dist < 1f) return false;
        Vector3 dir = toTarget / dist;

        bool stuck = Info.PathingStatus == PathingStatus.Stuck;
        int scan = Mathf.Min(BashScanCells, Mathf.CeilToInt(dist));
        Vector3Int start = Vector3Int.FloorToInt(Machine.transform.position) + Vector3Int.up;
        for (int step = 1; step <= scan; step++)
        {
            Vector3Int cell = start + Vector3Int.FloorToInt(dir * step);

            if (NavMap.Get(cell) == NavMap.Door || NavMap.Get(cell + Vector3Int.down) == NavMap.Door)
            {
                StructureInfo door = FindStructureAt(cell, true);
                if (door != null)
                {
                    BeginStructureBash(door);
                    return true;
                }
            }

            if (!stuck) continue;

            if (Block.GetBlock(World.GetBlock(cell)) != null)
            {
                BeginBlockBash(cell);
                return true;
            }

            StructureInfo structure = FindStructureAt(cell, false);
            if (structure != null)
            {
                BeginStructureBash(structure);
                return true;
            }
        }
        return false;
    }

    private void BeginStructureBash(StructureInfo structure)
    {
        _restoreTarget = Info.Target;
        _door = structure;
        Info.AcquireTarget(structure);
        Info.PathingStatus = PathingStatus.Pending;
    }

    private void BeginBlockBash(Vector3Int cell)
    {
        _restoreTarget = Info.Target;
        _blockCell = cell;
        _hasBlockCell = true;
    }

    private bool IsInAttackRange(StructureInfo door)
        => Vector3.Distance(Machine.transform.position, door.position) < Info.DistAttack + 0.5f;

    private bool IsDoorStillClosed(StructureInfo door)
    {
        Vector3Int baseCell = Vector3Int.FloorToInt(door.position);
        for (int y = 0; y < 2; y++)
            if (NavMap.Get(baseCell + new Vector3Int(0, y, 0)) == NavMap.Door)
                return true;
        return false;
    }

    private StructureInfo FindStructureAt(Vector3Int cell, bool doorOnly)
    {
        Vector3 probe = cell + new Vector3(0.5f, 0.5f, 0.5f);
        int count = Physics.OverlapSphereNonAlloc(probe, 1f, BashBuffer, Main.MaskEntity);
        for (int i = 0; i < count; i++)
        {
            if (!BashBuffer[i].TryGetComponent(out EntityMachine em)) continue;
            if (em.Info is not StructureInfo si || si.Destroyed) continue;
            if (doorOnly && em is not DoorMachine) continue;
            if (si.Natural && em is not DoorMachine) continue;
            return si;
        }
        return null;
    }
}
