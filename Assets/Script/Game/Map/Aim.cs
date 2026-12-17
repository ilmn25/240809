using UnityEngine;

/// <summary>Resolves the cell the cursor is targeting (map block, tree, placed
/// structure). Shared by the aim highlight and placement, which both render through
/// Terraform's single preview object.</summary>
public static class Aim
{
    private const float CellOffset = 0.02f;

    /// <summary>The cell currently under the cursor. Shared with placement so the aim
    /// highlight matches where a mining box / block would actually go. When hovering a
    /// structure, it snaps to the cell the structure occupies.</summary>
    public static Vector3Int Cell(bool mining)
    {
        if (Control.MouseTarget != null &&
            Control.MouseTarget.GetComponentInParent<EntityMachine>() is { } machine &&
            machine.Info is StructureInfo structure)
        {
            return Vector3Int.FloorToInt(structure.position);
        }

        return mining
            ? Vector3Int.FloorToInt(Control.MousePosition + Control.MouseDirection * CellOffset)
            : Vector3Int.FloorToInt(Control.MousePosition - Control.MouseDirection * CellOffset);
    }
}
