using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class ItemMachine : EntityMachine, IActionSecondaryPickUp
{    
    
    public static Info CreateInfo()
    {
        return new ItemInfo();
    }
    private ItemInfo ItemInfo => (ItemInfo)Info;

    private static readonly Collider[] CollisionArray = new Collider[40];
    private static int _collisionCount; 
    private float _deltaTime;
    private Light _glow;
    private const float Gravity = 35;
    private const float BounceFactor = 0.3f;
    private const float HorizontalDrag = 4f;
    public override void OnStart()
    {
        if (ItemInfo.StackOnSpawn)
        {
            ItemInfo nearbyItem;
            _collisionCount = Physics.OverlapSphereNonAlloc(transform.position, 2, CollisionArray, Main.MaskEntity);
            for (int i = 0; i < _collisionCount; i++)
            { 
                Collider col = CollisionArray[i];

                if (col.gameObject == gameObject)
                    continue;

                if (col.gameObject.name == "ItemPrefab")
                {
                    nearbyItem = col.GetComponent<ItemMachine>().ItemInfo;
                    if (nearbyItem.item.isSame(ItemInfo.item))
                    {
                        ItemInfo.item.Add(nearbyItem.item);
                        if (nearbyItem.item.isEmpty()) nearbyItem.Destroy();
                        if (ItemInfo.item.isFull()) break;
                    }
                }
            }
        } 
        
        ItemInfo.SpriteRenderer.sprite = Cache.LoadSprite("Sprite/" + ItemInfo.item.ID);
        // Cosmetic debris (blood pools, sweat) lies flat on the ground; a shadow would
        // just paint over the map under it. Pooled item objects are shared, so reset it.
        ItemInfo.SpriteRenderer.shadowCastingMode = ItemInfo.CanPickUp
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
        SetGlow(ItemInfo.item.Info.Glow);
        AddModule(new ItemSpriteCullModule()); 
        transform.rotation = Quaternion.Euler(90, Random.Range(0, 360), 0); 
        transform.localScale = Vector3.one * ItemInfo.item.Info.Scale;
        if (ItemInfo.Velocity == default) 
            ItemInfo.Velocity = new Vector3(Random.Range(-3, 3), 0, Random.Range(-3, 3));  
        if (Helper.IsHost()) StartCoroutine(Lifespan());
    }

    private IEnumerator Lifespan()
    {
        float despawn = ItemInfo.item.Info.DespawnTime;
        if (ItemInfo.despawn > 0) despawn = ItemInfo.despawn / 60f;
        if (despawn > 0f)
        {
            yield return new WaitForSeconds(despawn);
            ItemInfo.Destroy();
            yield break;
        }

        while (true)
        {
            yield return new WaitForSeconds(1f);
            if (!Torch.IsLit(ItemInfo.item)) continue;
            if (--ItemInfo.item.Durability <= 0)
            {
                ItemInfo.Destroy();
                yield break;
            }
        }
    }

    private void SetGlow(bool on)
    {
        if (!on)
        {
            if (_glow) _glow.enabled = false;
            return;
        }

        if (!_glow) _glow = transform.Find("Glow")?.GetComponent<Light>();
        if (!_glow) return;
        _glow.color = Torch.Color;
        _glow.range = Torch.LightRange;
        _glow.enabled = true;
        PointLights.Register(_glow, Torch.Color);
    }

    public override void OnUpdate()
    { 
        if (!ItemInfo.IsInRenderRange)  return;
        _deltaTime = Helper.GetDeltaTime();

        if (!IsMovable(transform.position))
        {
            // Cosmetic debris (blood pools) must not move: leave it exactly where it is.
            if (ItemInfo.item != null && !ItemInfo.item.Info.Pickupable) return;
            transform.position += new Vector3(0, 5, 0) * _deltaTime;
            return;
        }
        ItemInfo.Velocity += Gravity * _deltaTime * Vector3.down;
        ItemInfo.Velocity.y = Mathf.Max(ItemInfo.Velocity.y, -Gravity);
        ItemInfo.Velocity.x = Mathf.MoveTowards(ItemInfo.Velocity.x, 0f, HorizontalDrag * _deltaTime);
        ItemInfo.Velocity.z = Mathf.MoveTowards(ItemInfo.Velocity.z, 0f, HorizontalDrag * _deltaTime);
        Vector3 newPosition = transform.position + ItemInfo.Velocity * _deltaTime;
        
        if (IsMovable(newPosition))
        {
            transform.position = newPosition;
        }
        else
        { 
            ItemInfo.Velocity = -ItemInfo.Velocity * BounceFactor;
        }

        bool IsMovable(Vector3 pos)
        {
            // Equivalent to the old Physics.OverlapSphere(center y+0.2, radius 0.3)
            // which covered y from (pos.y-0.1) to (pos.y+0.5). Check all blocks in
            // that vertical range, matching MovementModule's box-footprint pattern.
            int minY = Mathf.FloorToInt(pos.y - 0.1f);
            int maxY = Mathf.FloorToInt(pos.y + 0.5f);
            int cx = Mathf.FloorToInt(pos.x);
            int cz = Mathf.FloorToInt(pos.z);
            for (int y = minY; y <= maxY; y++)
            {
                Vector3Int b = new Vector3Int(cx, y, cz);
                if (World.IsInWorldBounds(b) && NavMap.Get(b) != NavMap.Air)
                    return false;
            }
            return true;
        } 
    }
}
 