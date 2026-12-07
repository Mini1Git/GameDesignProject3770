using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class resetSkillsButton : MonoBehaviour
{
    Button resetButton;
    private void Awake()
    {
        resetButton = GetComponent<Button>();
    }
    private void Start()
    {
        resetButton.onClick.RemoveAllListeners();
        resetButton.onClick.AddListener(resetStats);
    }
    /// <summary>
    /// Resets stats points and gives back available stat points
    /// </summary>
    void resetStats()
    {
        var leveling = LevelingSystem.Instance;

        foreach (Stats stat in System.Enum.GetValues(typeof(Stats)))
        {
            leveling.availableStatPoints += leveling.playerStats[stat] - 1;
            leveling.playerStats[stat] = 1;
        }
        displayStatPoints.Instance.updateStatUI();
    }

}
