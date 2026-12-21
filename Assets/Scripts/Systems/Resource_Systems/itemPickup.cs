using UnityEngine;

public class itemPickup : MonoBehaviour
{
    public itemData item;
    [Min(1)] public int quantity = 1;
    public SpriteRenderer spriteRenderer;
    public float bobHeight = 0.1f;
    public float bobSpeed = 2f;
    public float pickupDelay;
    [Min(0.01f)] public float worldSize = 0.25f;

    bool runtimeDrop;
    bool collected;
    string pickupId;

    public void InitializeDrop(itemData droppedItem)
    {
        runtimeDrop = true;
        item = droppedItem;
    }

    // The kill location can change between the fight and a checkpoint reload.
    public void SetBossRewardId(string bossId)
    {
        pickupId = $"boss|{bossId}|{item.name}";
    }

    void Start()
    {
        // Scene loading restores collected pickups before Start.
        if (!runtimeDrop && item != null)
        {
            Vector3 p = transform.position;
            pickupId ??= System.FormattableString.Invariant($"{gameObject.scene.path}|{item.name}|{p.x:R},{p.y:R},{p.z:R}");
            if (saveSystem.collectedPickups.Contains(pickupId))
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
        }
        showItem();
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        // Scale only the visual, leaving the pickup trigger and bobbing intact.
        Vector3 size = spriteRenderer.sprite.bounds.size;
        Vector3 scale = spriteRenderer.transform.lossyScale;
        float longest = Mathf.Max(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y));
        if (longest > 0f) spriteRenderer.transform.localScale *= worldSize / longest;
    }

    void Update()
    {
        if (pickupDelay > 0) pickupDelay -= Time.deltaTime;

        float height = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        spriteRenderer.transform.localPosition = new Vector3(0, height, 0);
    }

    private void OnValidate()
    {
        showItem();
    }

    void showItem()
    {
        if (item != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = item.icon;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collected || pickupDelay > 0) return;

        inventory playerInventory = collision.GetComponent<inventory>();
        if (playerInventory == null) return;

        if (playerInventory.addItem(item, quantity))
        {
            collected = true;
            if (pickupId != null) saveSystem.collectedPickups.Add(pickupId);
            Destroy(gameObject);
        }
    }
}
