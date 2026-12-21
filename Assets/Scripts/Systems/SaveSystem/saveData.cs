using System;
using System.Collections.Generic;

// everything that gets written into a save file (save.json and the slot_1/2/3.json files)
[Serializable]
public class saveData
{
    // items are saved by their asset name, empty slots are ""
    public string[] inventorySlots;
    public string[] weaponSlots;
    public int[] inventoryQuantities;
    public string[] quickSlots;
    public string[] spellSlots;
    public int activeQuickSlot;
    public int activeSpellSlot;
    public string quickUseItem;

    public int level;
    public int xp;
    public int xpToNextLevel;
    public int statPoints;
    public List<statSave> stats = new List<statSave>();

    public int skillPoints;
    public List<string> unlockedSkills = new List<string>();

    public string checkpointScene = "";
    public List<int> eatenCheckpoints = new List<int>();
    public List<string> defeatedBosses = new List<string>();
    public bool relayIntroSeen;
    public List<string> collectedPickups = new List<string>();

    // only used by the save slots: where the player was standing when they saved
    public string sceneName = "";
    public float playerX;
    public float playerY;
    public string saveTime = ""; // shown on the slot button, e.g. "21 Dec 2026 16:40"
}

[Serializable]
public class statSave
{
    public string stat;
    public int value;
}
