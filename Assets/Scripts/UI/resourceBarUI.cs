using UnityEngine;
using UnityEngine.UI;

public class resourceBarUI : MonoBehaviour
{
    [SerializeField] private RectTransform healthBar;   // Health fill
    [SerializeField] private RectTransform staminaBar;  // Stamina fill
    [SerializeField] private RectTransform manaBar;     // Mana fill
    [SerializeField] private player playerScript;       // optional, found by tag if empty

    Vector2 healthFull, staminaFull, manaFull;          // full size of each fill
    private Graphic staminaBackground;
    private Color backgroundColor;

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
    }

    void Update()
    {
        if (playerScript == null) return;

        Fill(healthBar,  playerScript.health,                 playerScript.maxHealth,  healthFull);
        var stamina = Stamina_System.Instance;
        Fill(staminaBar, stamina.Stamina, playerScript.maxStamina, staminaFull);
        if (staminaBackground != null)
        {
            float flash = Mathf.Clamp01(1f - (Time.unscaledTime - stamina.LastInsufficientTime) / 0.22f);
            staminaBackground.color = Color.Lerp(backgroundColor, Color.red, flash);
        }
        Fill(manaBar,    Mana_System.Instance.Mana,       playerScript.maxMana,    manaFull);
    }

    // sets the fill's width to value/max of its full width (clamped between empty and full)
    void Fill(RectTransform bar, float value, float max, Vector2 full)
    {
        float ratio = max > 0 ? Mathf.Clamp01(value / max) : 0;
        bar.sizeDelta = new Vector2(ratio * full.x, full.y);
    }
}
