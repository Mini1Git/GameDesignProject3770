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
    public player player;
    
    [Header("Level settings")]
    public int currentLevel = 1; // this is the current level of the player
    public int currentXP;
    public int xpToNextLVL;
    [Header("Levels needed for one skill point")]
    public int levelsToOneSkillPoint = 1;

    // player inputs here
    InputAction openLevelMenuInput;
    PlayerInput playerInput;
    bool openLeveling = false;

    [Header("Stat points")]
    public int availableStatPoints = 0;
    [Header("Player Stats")]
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

    GameObject skillMenu;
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

        //playerInput initialization, always need to do this.
        playerInput = new PlayerInput();
    }
    private void Start()
    {
        
        //gainXP(320000); //lvl 99
        skillMenu = GameObject.FindGameObjectWithTag("skillUI"); // this gets and initially sets the skillmenu to inactive.
        skillMenu.SetActive(false);

    }
    private void OnEnable()
    {
        playerInput.Enable();
        openLevelMenuInput = playerInput.PlayerGame.toggleInventory; // ik it says toggleInventory but still same. "tab"
        
        openLevelMenuInput.performed += toggleLevelSystem; 
    }
    public void toggleLevelSystem(InputAction.CallbackContext ctx)
    {
        
        skillMenu.SetActive(!openLeveling);
        openLeveling = !openLeveling; // flips each time u tab, in sync with inventory.
        if (openLeveling)
        {
            displaySkillPoints.Instance.updateSkillUI(); 
            displayStatPoints.Instance.updateStatUI();
        }
    }

    private void OnDisable()
    {
        playerInput.Disable();
    }
    public void levelUp()
    {
        currentLevel++;
        
        if (currentLevel % levelsToOneSkillPoint == 0)
        {
            SkillSystem.Instance.availableSkillPoints++;
        }
        availableStatPoints++;

        //update UI
        displayLevel.Instance.updateLevelUI(true);
        

        

        
    }

    public void increaseVitality()
    {
        if (availableStatPoints == 0)
        {
            return;
        }
        playerStats[Stats.Vitality] += 1;
        availableStatPoints--;
    }
    public void increaseEndurance()
    {
        if (availableStatPoints == 0)
        {
            return;
        }
        playerStats[Stats.Endurance] += 1;
        availableStatPoints--;
    }
    public void increaseStrength()
    {
        if (availableStatPoints == 0)
        {
            return;
        }
        playerStats[Stats.Strength] += 1;
        availableStatPoints--;
    }
    public void increaseAgility()
    {
        if (availableStatPoints == 0)
        {
            return;
        }
        playerStats[Stats.Agility] += 1;
        availableStatPoints--;
    }
    public void increaseMagic()
    {
        if (availableStatPoints == 0)
        {
            return;
        }
        playerStats[Stats.Magic] += 1;
        availableStatPoints--;
    }

    public void gainXP(int xpGained)
    {
        currentXP += xpGained;
        xpToNextLVL = currentLevel * currentLevel;

        while (currentXP >= xpToNextLVL)
        {
            currentXP -= xpToNextLVL;
            levelUp();
            xpToNextLVL = currentLevel * currentLevel; // XP needed for the NEW level
        }
    }

}
