using UnityEngine;

public static class dropTable
{
    const float spread = 0.5f;

    static readonly string[] potionNames = { "MinorHealthPotion", "MediumHealthPotion", "MajorHealthPotion" };
    static readonly float[] potionChances = { 15f, 8f, 3f };

    public static void dropLoot(Vector3 position)
    {
        itemPickup pickupPrefab = Resources.Load<itemPickup>("Loot/HealthPotionPickup");
        if (pickupPrefab == null)
        {
            Debug.LogWarning("dropTable: couldn't load Resources/Loot/HealthPotionPickup");
            return;
        }

        for (int i = 0; i < potionNames.Length; i++)
        {
            if (Random.Range(0f, 100f) >= potionChances[i]) continue;

            itemData item = Resources.Load<itemData>("Loot/" + potionNames[i]);
            if (item == null)
            {
                Debug.LogWarning("dropTable: couldn't load Resources/Loot/" + potionNames[i]);
                continue;
            }

            Vector3 offset = new Vector3(Random.Range(-spread, spread), Random.Range(-spread, spread), 0);
            itemPickup pickup = Object.Instantiate(pickupPrefab, position + offset, Quaternion.identity);
            pickup.InitializeDrop(item);
        }
    }
}