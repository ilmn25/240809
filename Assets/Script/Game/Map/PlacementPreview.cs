using UnityEngine;

public static class PlacementPreview
{
    private const float PreviewSpeed = 40f;
    private const float PulseDuration = 0.14f;
    private const float PulseScale = 0.1f;
    private const float Opacity = 0.45f;
    private static readonly Color ValidColor = new(1f, 1f, 1f, Opacity);
    private static readonly Color InvalidColor = new(1f, 0.15f, 0.15f, Opacity);
    private static readonly Vector3 StructureScale = new(1f, 1.41421f, 1f);

    private static GameObject _blockObject;
    private static GameObject _structureObject;
    private static SpriteRenderer _structureRenderer;
    private static Item _shownItem;
    private static bool _shownValid;
    private static Vector3Int _shownCell;
    private static Vector3 _position;
    private static bool _hasPosition;
    private static bool _hasCell;
    private static float _pulse;

    public static void Initialize()
    {
        if (_blockObject != null) return;

        _blockObject = Object.Instantiate(Resources.Load<GameObject>("Prefab/BlockPrefab"));
        _blockObject.name = "BlockPreview";
        _blockObject.SetActive(false);

        _structureObject = new GameObject("StructurePreview");
        _structureRenderer = _structureObject.AddComponent<SpriteRenderer>();
        _structureRenderer.sharedMaterial = WireframeBox.CreateMaterial();
        _structureObject.SetActive(false);
    }

    public static void Hide()
    {
        if (_blockObject != null) _blockObject.SetActive(false);
        if (_structureObject != null) _structureObject.SetActive(false);
        _shownItem = null;
        _hasPosition = false;
        _hasCell = false;
        _pulse = 0f;
    }

    public static void Show(Item item, Vector3Int cell, bool valid)
    {
        if (item == null || item.Type is not (ItemType.Block or ItemType.Structure))
        {
            Hide();
            return;
        }

        bool structure = item.Type == ItemType.Structure;
        _blockObject.SetActive(!structure);
        _structureObject.SetActive(structure);

        if (!_hasCell || cell != _shownCell)
        {
            _shownCell = cell;
            _hasCell = true;
            _pulse = 1f;
        }

        if (item != _shownItem || valid != _shownValid)
        {
            _shownItem = item;
            _shownValid = valid;
            if (structure)
            {
                _structureRenderer.sprite = Cache.LoadSprite("Sprite/" + item.ID);
                _structureRenderer.color = valid ? ValidColor : InvalidColor;
            }
            else
            {
                BlockPreview.Apply(_blockObject, item.ID, 1f, valid);
            }
        }

        Vector3 target = structure
            ? (Vector3)cell + StructureOffset(item.ID)
            : new Vector3(cell.x + 0.5f, cell.y, cell.z + 0.5f);
        _position = _hasPosition ? Vector3.Lerp(_position, target, Time.deltaTime * PreviewSpeed) : target;
        _hasPosition = true;

        _pulse = Mathf.Max(0f, _pulse - Time.deltaTime / PulseDuration);
        float scale = 1f + PulseScale * _pulse * _pulse;
        if (structure)
        {
            _structureObject.transform.position = _position;
            _structureObject.transform.rotation = ViewPort.CurrentRotation;
            _structureObject.transform.localScale = StructureScale * scale;
            return;
        }

        _blockObject.transform.position = _position;
        _blockObject.transform.localScale = Vector3.one * scale;
    }

    public static void Pulse() => _pulse = 1f;

    private static Vector3 StructureOffset(ID id) =>
        Entity.Dictionary.TryGetValue(id, out Entity entity) ? entity.SpawnOffset : Vector3.zero;
}
