using UnityEngine;

public enum consumableResource { Health, Mana }

[CreateAssetMenu(fileName = "newConsumable", menuName = "Inventory/Consumable")]
public class consumableData : itemData
{
    public consumableResource resource;
    [Min(1)] public int maxStack = 5;
    [Min(0)] public float restoreAmount;
    [Range(0, 1)] public float restoreMaxFraction = 0.35f;
    public override int MaxStack => Mathf.Max(1, maxStack);

    public bool TryUse(player owner)
    {
        if (owner == null || owner.health <= 0) return false;
        if (resource == consumableResource.Health)
        {
            float amount = restoreAmount + owner.maxHealth * restoreMaxFraction;
            if (amount <= 0 || owner.health >= owner.maxHealth) return false;
            owner.heal(amount);
            return true;
        }
        Mana_System mana = Mana_System.Instance;
        float manaAmount = restoreAmount + owner.maxMana * restoreMaxFraction;
        if (mana == null || manaAmount <= 0 || mana.Mana >= owner.maxMana) return false;
        mana.Mana += manaAmount;
        return true;
    }

    void OnEnable() { type = itemType.item; }
    void OnValidate() { type = itemType.item; }
}
