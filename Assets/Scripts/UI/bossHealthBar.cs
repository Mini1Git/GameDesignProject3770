using TMPro;
using UnityEngine;

// boss health bar at the top of the screen
public class bossHealthBar : MonoBehaviour
{
    public TMP_Text nameText;
    public RectTransform fill;
    public RectTransform changeFill;
    public float changeDelay = 0.5f;
    public float changeSpeed = 0.5f;

    enemyBase boss;
    float fullWidth;
    float shownHealth = 1f;
    float changeHealth = 1f;
    float changeTimer;

    void Awake()
    {
        fullWidth = fill.sizeDelta.x;
    }

    public void show(enemyBase target, string bossName)
    {
        boss = target;
        nameText.text = bossName;
    }

    void Update()
    {
        float ratio = 0f;
        if (boss != null && boss.maxHealth > 0) ratio = Mathf.Clamp01((float)boss.health / boss.maxHealth);

        // the light bar catches up after a delay
        if (ratio < shownHealth)
        {
            shownHealth = ratio;
            changeTimer = changeDelay;
        }
        if (ratio > shownHealth)
        {
            shownHealth = ratio;
            changeHealth = Mathf.Max(changeHealth, ratio);
        }

        changeTimer -= Time.deltaTime;
        if (changeTimer <= 0)
        {
            changeHealth = Mathf.MoveTowards(changeHealth, shownHealth, changeSpeed * Time.deltaTime);
        }

        fill.sizeDelta = new Vector2(fullWidth * shownHealth, fill.sizeDelta.y);
        changeFill.sizeDelta = new Vector2(fullWidth * changeHealth, changeFill.sizeDelta.y);
    }
}
