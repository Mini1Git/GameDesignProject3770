using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Two kinds of saves live here:
// 1. save.json  - the "current run" file. Saved automatically before changing scenes, at checkpoints
//                 and on death, then loaded again by the next scene. It is wiped when the game starts.
// 2. slot_1.json, slot_2.json, slot_3.json - the save slots the player picks from the pause menu.
//                 These are never wiped, so Load Game in the main menu can use them.
// All files are in Application.persistentDataPath (on Windows: AppData/LocalLow/<company>/<game>).
public static class saveSystem
{
    public const int slotCount = 3;

    // checkpoints and bosses
    public static string checkpointScene = "";
    public static List<int> eatenCheckpoints = new List<int>();
    public static List<string> defeatedBosses = new List<string>();
    public static bool relayIntroSeen;
    public static readonly HashSet<string> collectedPickups = new HashSet<string>();

    // set when a slot is loaded, so the player is moved to where they saved once the scene is ready
    static bool hasLoadedPosition;
    static Vector2 loadedPosition;

    static string getSavePath()
    {
        return Path.Combine(Application.persistentDataPath, "save.json");
    }

    static string getSlotPath(int slot)
    {
        return Path.Combine(Application.persistentDataPath, "slot_" + slot + ".json");
    }

    // unity runs this once when the game starts
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void onGameStart()
    {
        // every new run starts fresh (the save slots are kept)
        clearProgress();

        // load the save every time a scene is loaded
        SceneManager.sceneLoaded -= onSceneLoaded;
        SceneManager.sceneLoaded += onSceneLoaded;
    }

    static void onSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        load();

        // checkpoints move the player in Start(), so wait until LateUpdate to put them where they saved
        if (hasLoadedPosition)
        {
            hasLoadedPosition = false;
            new GameObject("Move Player To Save Position").AddComponent<moveToSavePosition>().position = loadedPosition;
        }
    }

    public static void deleteSave()
    {
        relayIntroSeen = false;
        collectedPickups.Clear();
        if (File.Exists(getSavePath())) File.Delete(getSavePath());
    }

    // forget everything from the current run
    static void clearProgress()
    {
        deleteSave();
        checkpointScene = "";
        eatenCheckpoints = new List<int>();
        defeatedBosses = new List<string>();
        hasLoadedPosition = false;
    }

    // ───────────────────────── New game / save slots ─────────────────────────

    // main menu > New Game
    public static void newGame(string firstScene)
    {
        clearProgress();
        Time.timeScale = 1f;
        SceneManager.LoadScene(firstScene);
    }

    public static bool slotExists(int slot)
    {
        return File.Exists(getSlotPath(slot));
    }

    // reads a slot so the menu can show what is in it. returns null for an empty slot
    public static saveData getSlotInfo(int slot)
    {
        if (!slotExists(slot)) return null;
        try
        {
            return JsonUtility.FromJson<saveData>(File.ReadAllText(getSlotPath(slot)));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("could not read save slot " + slot + ": " + e.Message);
            return null;
        }
    }

    // pause menu > Save > pick a slot
    public static bool saveToSlot(int slot)
    {
        saveData data = buildSaveData();
        if (data == null)
        {
            Debug.LogWarning("nothing to save, there is no player in this scene");
            return false;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        data.sceneName = SceneManager.GetActiveScene().name;
        data.playerX = playerObject.transform.position.x;
        data.playerY = playerObject.transform.position.y;
        data.saveTime = System.DateTime.Now.ToString("dd MMM yyyy HH:mm");

        File.WriteAllText(getSlotPath(slot), JsonUtility.ToJson(data, true));
        Debug.Log("saved game to " + getSlotPath(slot));
        return true;
    }

    // main menu > Load Game, or pause menu > Load. loads the slot's scene and puts the player back where they saved
    public static void loadSlot(int slot)
    {
        saveData data = getSlotInfo(slot);
        if (data == null || string.IsNullOrEmpty(data.sceneName))
        {
            Debug.LogWarning("save slot " + slot + " is empty");
            return;
        }

        // the slot becomes the current run, so load() picks it up when the scene opens
        clearProgress();
        File.WriteAllText(getSavePath(), JsonUtility.ToJson(data, true));
        loadedPosition = new Vector2(data.playerX, data.playerY);
        hasLoadedPosition = true;

        Time.timeScale = 1f;
        SceneManager.LoadScene(data.sceneName);
    }

    // ───────────────────────── Current run (save.json) ─────────────────────────

    public static void save()
    {
        saveData data = buildSaveData();
        if (data == null) return;

        File.WriteAllText(getSavePath(), JsonUtility.ToJson(data, true));
        Debug.Log("saved game to " + getSavePath());
    }

    // collects the player's items, level, skills and world progress. returns null if there is no player
    static saveData buildSaveData()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null || LevelingSystem.Instance == null || SkillSystem.Instance == null) return null;

        saveData data = new saveData();

        inventory playerInventory = playerObject.GetComponent<inventory>();
        data.inventorySlots = getItemNames(playerInventory.inventorySlots);
        data.weaponSlots = getItemNames(playerInventory.weaponSlots);
        data.inventoryQuantities = (int[])playerInventory.inventoryQuantities.Clone();
        data.quickSlots = getItemNames(playerInventory.quickSlots);
        data.spellSlots = getItemNames(playerInventory.spellSlots);
        data.activeQuickSlot = playerInventory.activeQuickSlot;
        data.activeSpellSlot = playerInventory.activeSpellSlot;
        data.quickUseItem = playerInventory.quickUseItem == null ? "" : playerInventory.quickUseItem.name;

        LevelingSystem leveling = LevelingSystem.Instance;
        data.level = leveling.currentLevel;
        data.xp = leveling.currentXP;
        data.xpToNextLevel = leveling.xpToNextLVL;
        data.statPoints = leveling.availableStatPoints;
        foreach (KeyValuePair<Stats, int> stat in leveling.playerStats)
        {
            statSave savedStat = new statSave();
            savedStat.stat = stat.Key.ToString();
            savedStat.value = stat.Value;
            data.stats.Add(savedStat);
        }

        data.skillPoints = SkillSystem.Instance.availableSkillPoints;
        foreach (KeyValuePair<skill_SO, bool> skill in SkillSystem.Instance.skillsDictionary)
        {
            if (skill.Value) data.unlockedSkills.Add(skill.Key.name);
        }

        data.checkpointScene = checkpointScene;
        data.eatenCheckpoints = new List<int>(eatenCheckpoints);
        data.defeatedBosses = new List<string>(defeatedBosses);
        data.relayIntroSeen = relayIntroSeen;
        data.collectedPickups.AddRange(collectedPickups);
        return data;
    }

    public static void load()
    {
        if (!File.Exists(getSavePath())) return;

        // scenes like the main menu have no player, so there is nothing to load into
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null || LevelingSystem.Instance == null || SkillSystem.Instance == null) return;

        saveData data = JsonUtility.FromJson<saveData>(File.ReadAllText(getSavePath()));
        saveDatabase database = Resources.Load<saveDatabase>("saveDatabase");

        inventory playerInventory = playerObject.GetComponent<inventory>();
        loadItems(data.inventorySlots, playerInventory.inventorySlots, database);
        System.Array.Resize(ref playerInventory.weaponSlots, Mathf.Max(playerInventory.weaponSlots.Length, data.weaponSlots?.Length ?? 0));
        loadItems(data.weaponSlots, playerInventory.weaponSlots, database);
        playerInventory.inventoryQuantities = data.inventoryQuantities ?? new int[playerInventory.inventorySlots.Length];
        loadItems(data.quickSlots, playerInventory.quickSlots, database);
        loadItems(data.spellSlots, playerInventory.spellSlots, database);
        playerInventory.activeQuickSlot = data.activeQuickSlot;
        playerInventory.activeSpellSlot = data.activeSpellSlot;
        playerInventory.quickUseItem = string.IsNullOrEmpty(data.quickUseItem) ? null : database.findItem(data.quickUseItem) as consumableData;
        playerInventory.NormalizeStorage();

        LevelingSystem leveling = LevelingSystem.Instance;
        leveling.currentLevel = data.level;
        leveling.currentXP = data.xp;
        leveling.xpToNextLVL = data.xpToNextLevel;
        leveling.availableStatPoints = data.statPoints;
        foreach (statSave savedStat in data.stats)
        {
            if (System.Enum.TryParse(savedStat.stat, out Stats stat))
            {
                leveling.playerStats[stat] = savedStat.value;
            }
        }

        SkillSystem.Instance.availableSkillPoints = data.skillPoints;
        foreach (string skillName in data.unlockedSkills)
        {
            skill_SO skill = database.findSkill(skillName);
            if (skill != null) SkillSystem.Instance.skillsDictionary[skill] = true;
        }

        checkpointScene = data.checkpointScene;
        eatenCheckpoints = data.eatenCheckpoints ?? new List<int>();
        defeatedBosses = data.defeatedBosses ?? new List<string>();
        relayIntroSeen = data.relayIntroSeen;
        collectedPickups.Clear();
        if (data.collectedPickups != null) collectedPickups.UnionWith(data.collectedPickups);

        // so the skill buttons show the loaded skills as unlocked
        foreach (skillButton button in Object.FindObjectsByType<skillButton>(FindObjectsInactive.Include))
        {
            button.applyColoursInEditor();
        }

        // use the loaded stats and skills, then start the level with full health, mana and stamina
        player playerScript = playerObject.GetComponent<player>();
        playerScript.updatePlayerStats();
        playerScript.activateSkills();
        playerScript.health = playerScript.maxHealth;
        playerScript.mana = playerScript.maxMana;
        playerScript.stamina = playerScript.maxStamina;
        playerInventory.NotifyChanged();
    }

    // ───────────────────────── Checkpoints ─────────────────────────

    public static void eatCheckpoint(int order)
    {
        // new level, new list
        string scene = SceneManager.GetActiveScene().name;
        if (checkpointScene != scene)
        {
            checkpointScene = scene;
            eatenCheckpoints.Clear();
        }
        if (!eatenCheckpoints.Contains(order)) eatenCheckpoints.Add(order);
    }

    public static bool isCheckpointEaten(int order)
    {
        return checkpointScene == SceneManager.GetActiveScene().name && eatenCheckpoints.Contains(order);
    }

    // the newest checkpoint is the one with the biggest number
    public static bool isLatestCheckpoint(int order)
    {
        if (!isCheckpointEaten(order)) return false;
        foreach (int other in eatenCheckpoints)
        {
            if (other > order) return false;
        }
        return true;
    }

    static string[] getItemNames(itemData[] slots)
    {
        string[] names = new string[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            names[i] = slots[i] == null ? "" : slots[i].name;
        }
        return names;
    }

    static void loadItems(string[] names, itemData[] slots, saveDatabase database)
    {
        System.Array.Clear(slots, 0, slots.Length);
        if (names == null) return;
        for (int i = 0; i < slots.Length && i < names.Length; i++)
        {
            if (names[i] == "")
            {
                slots[i] = null;
            }
            else
            {
                slots[i] = database.findItem(names[i]);
                if (slots[i] == null) Debug.LogWarning("could not find item " + names[i] + ", right click the save database and press find all");
            }
        }
    }
}

// made by saveSystem after loading a slot. waits for the first LateUpdate (after the checkpoints
// have run Start) and then moves the player to where they were standing when they saved
public class moveToSavePosition : MonoBehaviour
{
    public Vector2 position;

    void LateUpdate()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            Rigidbody2D body = playerObject.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            playerObject.transform.position = new Vector3(position.x, position.y, playerObject.transform.position.z);
        }
        Destroy(gameObject);
    }
}
