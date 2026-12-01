using UnityEngine;

public static class DamageRatioKnockback
{
    public static float CalculateDistance(int damage, int maxHealth, float multiplier, float maxDistance)
    {
        if (damage <= 0 || maxHealth <= 0 || multiplier <= 0f || maxDistance <= 0f) return 0f;

        float damageRatio = (float)damage / maxHealth;
        return Mathf.Min(damageRatio * multiplier, maxDistance);
    }
}
