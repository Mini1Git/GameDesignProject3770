using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Append new groups to preserve existing prefab group indices.
public enum slotGroup { inventory, quick, spell, weapon }

public class inventory : MonoBehaviour
{
    public itemData[] inventorySlots = new itemData[12];
    public int[] inventoryQuantities = new int[12];
    public itemData[] weaponSlots = new itemData[12];
    public itemData[] quickSlots = new itemData[4];
    public itemData[] spellSlots = new itemData[3];
    public int activeQuickSlot;
    public int activeSpellSlot;
    public consumableData quickUseItem;
    public SpriteRenderer mainHandRenderer;
    public itemPickup pickupPrefab;
    public float dropDistance = 0.6f;
    public event Action onChanged;
    PlayerInput playerInput;
    player playerScript;

    void Awake()
    {
        playerInput = new PlayerInput();
        playerScript = GetComponent<player>();
        NormalizeStorage();
    }
    void OnEnable()
    {
        playerInput.PlayerGame.cycleQuickSlot.performed += onCycleQuickSlot;
        playerInput.PlayerGame.cycleSpell.performed += onCycleSpell;
        playerInput.PlayerGame.UseQuickItem.performed += onUseQuickItem;
        playerInput.Enable();
    }
    void OnDisable()
    {
        playerInput.PlayerGame.cycleQuickSlot.performed -= onCycleQuickSlot;
        playerInput.PlayerGame.cycleSpell.performed -= onCycleSpell;
        playerInput.PlayerGame.UseQuickItem.performed -= onUseQuickItem;
        playerInput.Disable();
    }
    void OnDestroy() { playerInput?.Dispose(); }
    void Start() { NotifyChanged(); }

    public itemData[] getSlots(slotGroup group)
    {
        switch (group)
        {
            case slotGroup.quick: return quickSlots;
            case slotGroup.spell: return spellSlots;
            case slotGroup.weapon: return weaponSlots;
            default: return inventorySlots;
        }
    }
    public itemData getItem(slotGroup group, int index)
    {
        itemData[] slots = getSlots(group);
        return index >= 0 && index < slots.Length ? slots[index] : null;
    }
    public int GetQuantity(slotGroup group, int index)
    {
        if (getItem(group, index) == null) return 0;
        return group == slotGroup.inventory ? inventoryQuantities[index] : 1;
    }
    public itemData getActiveQuickItem() { return getItem(slotGroup.quick, activeQuickSlot); }
    public itemData getActiveSpell() { return getItem(slotGroup.spell, activeSpellSlot); }
    public bool canPlace(slotGroup group, itemData item)
    {
        if (item == null) return true;
        if (group == slotGroup.quick || group == slotGroup.weapon) return item is weaponData;
        if (group == slotGroup.spell) return item is spell_SO;
        return !(item is weaponData);
    }
    bool ValidIndex(slotGroup group, int index) { return index >= 0 && index < getSlots(group).Length; }
    public bool canMove(slotGroup fromGroup, int fromIndex, slotGroup toGroup, int toIndex)
    {
        return ValidIndex(fromGroup, fromIndex) && ValidIndex(toGroup, toIndex)
            && canPlace(toGroup, getItem(fromGroup, fromIndex)) && canPlace(fromGroup, getItem(toGroup, toIndex));
    }

    // Atomic pickup: the world pickup remains if the full amount cannot fit.
    public bool addItem(itemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        slotGroup group = item is weaponData ? slotGroup.weapon : slotGroup.inventory;
        itemData[] slots = getSlots(group);
        long capacity = 0;
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == null) capacity += item.MaxStack;
            else if (slots[i] == item) capacity += item.MaxStack - GetQuantity(group, i);
        if (item is spell_SO) foreach (itemData spell in spellSlots) if (spell == null) capacity++;
        if (capacity < amount) return false;
        if (item is spell_SO)
            for (int i = 0; i < spellSlots.Length && amount > 0; i++)
                if (spellSlots[i] == null) { spellSlots[i] = item; amount--; }
        for (int i = 0; i < slots.Length && amount > 0; i++)
        {
            if (slots[i] != item || item.MaxStack == 1) continue;
            int added = Mathf.Min(amount, item.MaxStack - GetQuantity(group, i));
            inventoryQuantities[i] += added;
            amount -= added;
        }
        for (int i = 0; i < slots.Length && amount > 0; i++)
        {
            if (slots[i] != null) continue;
            int added = Mathf.Min(amount, item.MaxStack);
            slots[i] = item;
            if (group == slotGroup.inventory) inventoryQuantities[i] = added;
            amount -= added;
        }
        NotifyChanged();
        return true;
    }
    public void moveItem(slotGroup fromGroup, int fromIndex, slotGroup toGroup, int toIndex)
    {
        if (fromGroup == toGroup && fromIndex == toIndex || !canMove(fromGroup, fromIndex, toGroup, toIndex)) return;
        itemData[] from = getSlots(fromGroup), to = getSlots(toGroup);
        itemData moving = from[fromIndex];
        if (moving == null) return;
        if (fromGroup == slotGroup.inventory && toGroup == slotGroup.inventory && moving == to[toIndex] && moving.MaxStack > 1)
        {
            int transfer = Mathf.Min(inventoryQuantities[fromIndex], moving.MaxStack - inventoryQuantities[toIndex]);
            inventoryQuantities[fromIndex] -= transfer;
            inventoryQuantities[toIndex] += transfer;
            if (inventoryQuantities[fromIndex] == 0) from[fromIndex] = null;
        }
        else
        {
            int fromCount = GetQuantity(fromGroup, fromIndex), toCount = GetQuantity(toGroup, toIndex);
            from[fromIndex] = to[toIndex];
            to[toIndex] = moving;
            if (fromGroup == slotGroup.inventory) inventoryQuantities[fromIndex] = toCount;
            if (toGroup == slotGroup.inventory) inventoryQuantities[toIndex] = fromCount;
        }
        NotifyChanged();
    }
    public bool UseItem(slotGroup group, int index)
    {
        consumableData item = getItem(group, index) as consumableData;
        if (group != slotGroup.inventory || item == null || !item.TryUse(playerScript)) return false;
        if (--inventoryQuantities[index] <= 0) { inventorySlots[index] = null; inventoryQuantities[index] = 0; }
        NotifyChanged();
        return true;
    }
    public bool SetQuickItem(itemData item)
    {
        if (item != null && !(item is consumableData)) return false;
        quickUseItem = item as consumableData;
        NotifyChanged();
        return true;
    }
    public int GetQuickItemQuantity()
    {
        if (quickUseItem == null) return 0;
        int quantity = 0;
        for (int i = 0; i < inventorySlots.Length; i++)
            if (inventorySlots[i] == quickUseItem) quantity += inventoryQuantities[i];
        return quantity;
    }
    public bool UseQuickItem()
    {
        if (quickUseItem == null || pauseMenu.GameIsPaused || Time.timeScale <= 0) return false;
        int index = Array.IndexOf(inventorySlots, quickUseItem);
        return index >= 0 && UseItem(slotGroup.inventory, index);
    }
    public void dropItem(slotGroup group, int index)
    {
        itemData item = getItem(group, index);
        if (item == null || pickupPrefab == null) return;
        Vector3 direction = playerScript != null ? (Vector3)playerScript.AimDirection : transform.right;
        itemPickup pickup = Instantiate(pickupPrefab, transform.position + direction * dropDistance, Quaternion.identity);
        pickup.InitializeDrop(item);
        pickup.quantity = GetQuantity(group, index);
        pickup.pickupDelay = 1;
        getSlots(group)[index] = null;
        if (group == slotGroup.inventory) inventoryQuantities[index] = 0;
        NotifyChanged();
    }

    // Migrate legacy mixed inventories without discarding a weapon.
    public void NormalizeStorage()
    {
        if (inventoryQuantities == null) inventoryQuantities = new int[inventorySlots.Length];
        Array.Resize(ref inventoryQuantities, inventorySlots.Length);
        int legacyWeapons = 0, emptyWeapons = 0;
        foreach (itemData item in inventorySlots) if (item is weaponData) legacyWeapons++;
        foreach (itemData item in weaponSlots) if (item == null) emptyWeapons++;
        if (legacyWeapons > emptyWeapons) Array.Resize(ref weaponSlots, weaponSlots.Length + legacyWeapons - emptyWeapons);
        for (int i = 0; i < inventorySlots.Length; i++)
        {
            itemData item = inventorySlots[i];
            if (item is weaponData)
            {
                weaponSlots[Array.IndexOf(weaponSlots, null)] = item;
                inventorySlots[i] = null;
            }
            inventoryQuantities[i] = inventorySlots[i] == null ? 0 : Mathf.Clamp(inventoryQuantities[i], 1, item.MaxStack);
        }
        activeQuickSlot = Mathf.Clamp(activeQuickSlot, 0, quickSlots.Length - 1);
        activeSpellSlot = Mathf.Clamp(activeSpellSlot, 0, spellSlots.Length - 1);
    }
    public void NotifyChanged()
    {
        itemData item = getActiveQuickItem();
        if (mainHandRenderer != null)
        {
            mainHandRenderer.enabled = item != null;
            if (item != null) mainHandRenderer.sprite = item.icon;
        }
        if (getActiveSpell() == null) activeSpellSlot = nextFilledSlot(spellSlots, activeSpellSlot, 1);
        if (playerScript != null) playerScript.SetActiveSpell(getActiveSpell() as spell_SO);
        onChanged?.Invoke();
    }
    public void cycleQuickSlots(int direction) { activeQuickSlot = nextFilledSlot(quickSlots, activeQuickSlot, direction); NotifyChanged(); }
    public void cycleSpellSlots(int direction) { activeSpellSlot = nextFilledSlot(spellSlots, activeSpellSlot, direction); NotifyChanged(); }
    void onCycleQuickSlot(InputAction.CallbackContext ctx)
    {
        if (playerScript == null || !playerScript.canAct) return;
        float scroll = ctx.ReadValue<float>();
        if (scroll != 0) cycleQuickSlots(scroll < 0 ? 1 : -1);
    }
    void onCycleSpell(InputAction.CallbackContext ctx) { if (playerScript != null && playerScript.canAct) cycleSpellSlots(1); }
    void onUseQuickItem(InputAction.CallbackContext ctx)
    {
        if (playerScript != null && playerScript.isActiveAndEnabled && playerScript.canAct) UseQuickItem();
    }
    int nextFilledSlot(itemData[] slots, int current, int direction)
    {
        for (int i = 1; i <= slots.Length; i++)
        {
            int index = ((current + direction * i) % slots.Length + slots.Length) % slots.Length;
            if (slots[index] != null) return index;
        }
        return current;
    }
}
