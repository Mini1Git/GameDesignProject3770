using UnityEngine;
using UnityEngine.InputSystem;

// testing cheat, press F1 in the editor to get every item and skill and max out all stats
public class debugCheats : MonoBehaviour
{
    public int maxLevel = 99;
    public int maxStat = 99;

    void Update()
    {
        if (Application.isEditor && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            maxOut();
        }
    }

    void maxOut()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        player playerScript = playerObject.GetComponent<player>();
        inventory playerInventory = playerObject.GetComponent<inventory>();
        saveDatabase database = Resources.Load<saveDatabase>("saveDatabase");

        foreach (itemData item in database.items)
        {
            if (!hasItem(playerInventory, item))
            {
                playerInventory.addItem(item);
            }
        }

        for (int q = 0; q < playerInventory.quickSlots.Length; q++)
        {
            if (playerInventory.quickSlots[q] != null) continue;
            for (int i = 0; i < playerInventory.weaponSlots.Length; i++)
            {
                itemData item = playerInventory.weaponSlots[i];
                if (item != null && item.type == itemType.weapon)
                {
                    playerInventory.moveItem(slotGroup.weapon, i, slotGroup.quick, q);
                    break;
                }
            }
        }

        LevelingSystem leveling = LevelingSystem.Instance;
        leveling.currentLevel = maxLevel;
        leveling.currentXP = 0;
        leveling.xpToNextLVL = maxLevel * maxLevel;
        foreach (Stats stat in System.Enum.GetValues(typeof(Stats)))
        {
            leveling.playerStats[stat] = maxStat;
        }

        foreach (skill_SO skill in database.skills)
        {
            SkillSystem.Instance.skillsDictionary[skill] = true;
        }
        foreach (skillButton button in FindObjectsByType<skillButton>(FindObjectsInactive.Include))
        {
            button.applyColoursInEditor();
        }

        leveling.RefreshAfterStatsChange();
        playerScript.activateSkills();
        playerScript.health = playerScript.maxHealth;
        Mana_System.Instance.Mana = playerScript.maxMana;
        Stamina_System.Instance.Stamina = playerScript.maxStamina;

        playerInventory.NotifyChanged();
        displayLevel.Instance?.updateLevelUI(true);
        displayStatPoints.Instance?.updateStatUI();
        displaySkillPoints.Instance?.updateSkillUI();
    }

    bool hasItem(inventory playerInventory, itemData item)
    {
        foreach (itemData slot in playerInventory.weaponSlots)
        {
            if (slot == item) return true;
        }
        foreach (itemData slot in playerInventory.inventorySlots)
        {
            if (slot == item) return true;
        }
        foreach (itemData slot in playerInventory.quickSlots)
        {
            if (slot == item) return true;
        }
        foreach (itemData slot in playerInventory.spellSlots)
        {
            if (slot == item) return true;
        }
        return false;
    }
}
