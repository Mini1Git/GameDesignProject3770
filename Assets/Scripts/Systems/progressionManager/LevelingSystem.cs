using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public enum Stats
{
    Strength,
    Vitality,
    Agility,
    Magic, 
    Endurance
}

public class LevelingSystem : MonoBehaviour
{
    
    public static LevelingSystem Instance;
    public event Action onChanged;
    public player player;
    
    [Header("Level settings")]
    public int currentLevel = 1; // this is the current level of the player
    public int currentXP;
    public int xpToNextLVL;
    [Header("Levels needed for one skill point")]
    public int levelsToOneSkillPoint = 1;

    [Header("Stat points")]
    public int availableStatPoints = 0;
    //this dictionary stores the stats that a player can upgrade, and it's corresponding level.
    [SerializeField]
    [DictionaryDisplay(keyLabel = "Stat", valueLabel = "Level")]
    public Dictionary<Stats, int> playerStats = new Dictionary<Stats, int>() {
        {Stats.Strength, 1 },
        {Stats.Magic, 1 },
        {Stats.Agility, 1 },
        {Stats.Vitality, 1 },
        {Stats.Endurance, 1 }
    };

    public int getPlayerStat(Stats stat) { // this method is a getter for the current player's specific stat.
        playerStats.TryGetValue(stat, out var value);
        return value;
    }

    public void Awake()
    {
        // Check if an instance already exists
        if (Instance != null && Instance != this)
        {
            // Destroy this duplicate object immediately to enforce a single instance
            Destroy(gameObject);
            return;
        }

        // Set the active instance to this object
        Instance = this;
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<player>();


    }
    // Kept for any existing UnityEvent bindings; inventoryUI owns the Tab input.
    public void toggleLevelSystem(InputAction.CallbackContext ctx)
    {
        inventoryUI menu = FindAnyObjectByType<inventoryUI>();
        if (menu != null) menu.setOpen(!menu.isOpen);
    }

    public void levelUp()
    {
        currentLevel++;
        xpToNextLVL = currentLevel * currentLevel;
        
        if (currentLevel % levelsToOneSkillPoint == 0)
        {
            SkillSystem.Instance.availableSkillPoints++;
        }
        availableStatPoints++;

        //update UI
        if (displayLevel.Instance != null) displayLevel.Instance.updateLevelUI(true);
        onChanged?.Invoke();
        

        

        
    }

    public bool TryIncreaseStat(Stats stat)
    {
        if (availableStatPoints <= 0 || !playerStats.ContainsKey(stat)) return false;
        playerStats[stat]++;
        availableStatPoints--;
        RefreshAfterStatsChange();
        return true;
    }

    public void RefreshAfterStatsChange()
    {
        if (player != null) player.updatePlayerStats();
        onChanged?.Invoke();
    }

    public void increaseVitality() { TryIncreaseStat(Stats.Vitality); }
    public void increaseEndurance() { TryIncreaseStat(Stats.Endurance); }
    public void increaseStrength() { TryIncreaseStat(Stats.Strength); }
    public void increaseAgility() { TryIncreaseStat(Stats.Agility); }
    public void increaseMagic() { TryIncreaseStat(Stats.Magic); }

    public void gainXP(int xpGained)
    {
        currentXP += xpGained;
        xpToNextLVL = currentLevel * currentLevel;

        while (currentXP >= xpToNextLVL)
        {
            currentXP -= xpToNextLVL;
            levelUp();
        }
        onChanged?.Invoke();
    }

}
