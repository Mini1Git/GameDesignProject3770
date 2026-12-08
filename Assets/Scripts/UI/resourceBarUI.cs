using UnityEngine;
using UnityEngine.UI;

public class resourceBarUI : MonoBehaviour
{
    [SerializeField] private RectTransform healthBar;   // Health fill
    [SerializeField] private RectTransform staminaBar;  // Stamina fill
    [SerializeField] private RectTransform manaBar;     // Mana fill
    [SerializeField] private player playerScript;       // optional, found by tag if empty

    // second bar behind the health bar that shows how much changed
    public Color damageColor = new Color(1f, 0.85f, 0.4f);
    public Color healColor = new Color(0.4f, 1f, 0.4f);
    public float changeDelay = 0.5f;
    public float changeSpeed = 1f;

    Vector2 healthFull, staminaFull, manaFull;          // full size of each fill
    private Graphic staminaBackground;
    private Color backgroundColor;

    RectTransform healthChangeBar;
    Image healthChangeImage;
    float shownHealth = 1f;
    float changeHealth = 1f;
    float changeTimer;

    void Awake()
    {
        // if the slot is empty, find the player by its "Player" tag
        if (playerScript == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerScript = p.GetComponent<player>();
        }

        // remember each fill's size at full (keep them at full size in the scene)
        healthFull  = healthBar.sizeDelta;
        staminaFull = staminaBar.sizeDelta;
        staminaBackground = staminaBar.parent.GetComponent<Graphic>();
        if (staminaBackground != null) backgroundColor = staminaBackground.color;
        manaFull    = manaBar.sizeDelta;

        // copy the health bar and put the copy behind it
        healthChangeBar = Instantiate(healthBar, healthBar.parent);
        healthChangeBar.name = "healthChange";
        healthChangeBar.SetSiblingIndex(healthBar.GetSiblingIndex());
        healthChangeImage = healthChangeBar.GetComponent<Image>();
    }

    void Update()
    {
        if (playerScript == null) return;

        updateHealth();
        var stamina = Stamina_System.Instance;
        Fill(staminaBar, stamina.Stamina, playerScript.maxStamina, staminaFull);
        if (staminaBackground != null)
        {
            float flash = Mathf.Clamp01(1f - (Time.unscaledTime - stamina.LastInsufficientTime) / 0.22f);
            staminaBackground.color = Color.Lerp(backgroundColor, Color.red, flash);
        }
        Fill(manaBar,    Mana_System.Instance.Mana,       playerScript.maxMana,    manaFull);
    }

    void updateHealth()
    {
        float ratio = playerScript.maxHealth > 0 ? Mathf.Clamp01(playerScript.health / playerScript.maxHealth) : 0;

        // took damage, the red bar drops now and the second bar waits
        if (ratio < shownHealth)
        {
            shownHealth = ratio;
            changeTimer = changeDelay;
        }

        // healed, the second bar jumps up now and the red bar waits
        if (ratio > changeHealth)
        {
            if (changeHealth <= shownHealth) changeTimer = changeDelay;
            changeHealth = ratio;
        }

        changeTimer -= Time.deltaTime;
        if (changeTimer <= 0)
        {
            shownHealth = Mathf.MoveTowards(shownHealth, ratio, changeSpeed * Time.deltaTime);
            changeHealth = Mathf.MoveTowards(changeHealth, ratio, changeSpeed * Time.deltaTime);
        }

        if (changeHealth > ratio) healthChangeImage.color = damageColor;
        else healthChangeImage.color = healColor;

        Fill(healthBar, shownHealth, 1f, healthFull);
        Fill(healthChangeBar, changeHealth, 1f, healthFull);
    }

    // sets the fill's width to value/max of its full width (clamped between empty and full)
    void Fill(RectTransform bar, float value, float max, Vector2 full)
    {
        float ratio = max > 0 ? Mathf.Clamp01(value / max) : 0;
        bar.sizeDelta = new Vector2(ratio * full.x, full.y);
    }
}
