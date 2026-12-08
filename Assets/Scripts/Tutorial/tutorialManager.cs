using UnityEngine;
using UnityEngine.UI;

// walks the player through each lesson and opens the next gate when they finish it
public class tutorialManager : MonoBehaviour
{
    public static tutorialManager Instance;

    public dialogueBox dialogueBoxPrefab;
    public string speakerName = "???";
    public GameObject[] gates;
    public enemyBase dummy;
    public skill_SO sprintSkill;
    public float moveDistanceNeeded = 1f;
    public int lightHitsNeeded = 3;
    public int dummyBreakHealth = 6;
    public float sprintTimeNeeded = 1f;
    public int targetsNeeded = 2;

    int step;
    int lightHits;
    int targetsHit;
    float sprintTime;
    Vector3 startPosition;
    GameObject playerObject;
    player playerScript;
    inventory playerInventory;
    inventoryUI inventoryScreen;
    dialogueBox dialogue;

    private void Awake()
    {
        Instance = this;
        playerObject = GameObject.FindGameObjectWithTag("Player");
        playerScript = playerObject.GetComponent<player>();
        playerInventory = playerObject.GetComponent<inventory>();

        // the player finds their stick in this level, so they start with empty hands
        for (int i = 0; i < playerInventory.inventorySlots.Length; i++)
        {
            playerInventory.inventorySlots[i] = null;
        }
        for (int i = 0; i < playerInventory.quickSlots.Length; i++)
        {
            playerInventory.quickSlots[i] = null;
        }
        System.Array.Clear(playerInventory.weaponSlots, 0, playerInventory.weaponSlots.Length);
        System.Array.Clear(playerInventory.inventoryQuantities, 0, playerInventory.inventoryQuantities.Length);
    }

    void Start()
    {
        inventoryScreen = FindAnyObjectByType<inventoryUI>();
        startPosition = playerObject.transform.position;

        // use the same dialogue box as the npcs
        dialogue = FindAnyObjectByType<dialogueBox>();
        if (dialogue == null)
        {
            dialogue = Instantiate(dialogueBoxPrefab);
        }
        dialogue.showContinueHint(false);

        showStep();
    }

    void Update()
    {
        // the dummy and the targets tell us when they get hit, the other lessons are checked here
        if (step == 0 && Vector3.Distance(startPosition, playerObject.transform.position) > moveDistanceNeeded)
        {
            nextStep();
        }
        else if (step == 1 && hasAnyItem())
        {
            nextStep();
        }
        else if (step == 2 && playerInventory.getActiveQuickItem() != null && !inventoryScreen.isOpen)
        {
            nextStep();
        }
        else if (step == 5 && (dummy == null || dummy.health <= 0))
        {
            nextStep();
        }
        else if (step == 6 && hasSprint() && !inventoryScreen.isOpen)
        {
            nextStep();
        }
        else if (step == 7)
        {
            // only count time where the player is actually sprinting and moving
            bool moving = playerObject.GetComponent<Rigidbody2D>().linearVelocity.magnitude > 0.1f;
            if (playerScript.isSprinting && moving) sprintTime += Time.deltaTime;
            if (sprintTime >= sprintTimeNeeded) nextStep();
        }
    }

    public void dummyHit(bool heavy)
    {
        if (step == 3 && !heavy)
        {
            lightHits++;
            updateCount();
            if (lightHits >= lightHitsNeeded) nextStep();
        }
        else if (step == 4 && heavy)
        {
            nextStep();
        }
    }

    public void targetHit()
    {
        if (step != 8) return;

        targetsHit++;
        updateCount();
        if (targetsHit >= targetsNeeded) nextStep();
    }

    void nextStep()
    {
        // open the gate in front of the next room
        if (step == 0) openGate(0);
        if (step == 2) openGate(1);
        if (step == 7) openGate(2);
        if (step == 8) openGate(3);

        // after the sprint lesson every skill button works again
        if (step == 6) setSkillButtons(false);

        step++;

        // the dummy stops healing so the player can break it and get xp
        if (step == 5)
        {
            dummy.GetComponent<trainingDummy>().canBreak = true;
            dummy.health = dummyBreakHealth;
        }

        // only sprint can be picked while learning about skills
        if (step == 6) setSkillButtons(true);

        showStep();
    }

    void openGate(int index)
    {
        if (index < gates.Length) gates[index].SetActive(false);
    }

    bool hasAnyItem()
    {
        foreach (itemData item in playerInventory.weaponSlots)
        {
            if (item != null) return true;
        }
        foreach (itemData item in playerInventory.inventorySlots)
        {
            if (item != null) return true;
        }
        foreach (itemData item in playerInventory.quickSlots)
        {
            if (item != null) return true;
        }
        return false;
    }

    bool hasSprint()
    {
        SkillSystem.Instance.skillsDictionary.TryGetValue(sprintSkill, out bool unlocked);
        return unlocked;
    }

    void setSkillButtons(bool onlySprint)
    {
        foreach (skillButton button in FindObjectsByType<skillButton>(FindObjectsInactive.Include))
        {
            bool isSprint = button.associatedSkill == sprintSkill;
            button.GetComponent<Button>().interactable = isSprint || !onlySprint;
        }
    }

    // a new lesson, so the line types out
    void showStep()
    {
        dialogue.showLine(speakerName, getStepText());
    }

    // same lesson with a new count, so the line changes right away
    void updateCount()
    {
        dialogue.showLine(speakerName, getStepText());
        dialogue.finishLine();
    }

    string getStepText()
    {
        if (step == 0) return "You're finally awake... Use W A S D to move.";
        if (step == 1) return "You'll need a weapon. Walk over that stick to pick it up.";
        if (step == 2) return "Press TAB to open your inventory, drag the stick into a quick slot on the bottom row, then press TAB again to close it. You can scroll the mouse wheel to switch between quick slots.";
        if (step == 3) return "Left click to attack the dummy. (" + lightHits + "/" + lightHitsNeeded + ")";
        if (step == 4) return "Now hold left click to charge a heavy attack, then let go to strike.";
        if (step == 5) return "Good. Now finish off the dummy.";
        if (step == 6) return "Defeating enemies gives you XP. You leveled up and got a skill point! Press TAB, unlock Sprint in the skills menu, then close it.";
        if (step == 7) return "Hold SHIFT while moving to sprint.";
        if (step == 8) return "Stand behind the marked line. Hold right click to aim, then let go to cast at the targets. (" + targetsHit + "/" + targetsNeeded + ") Press C to switch spells.";
        return "That's all I can teach you. Walk through the door... and good luck.";
    }
}
