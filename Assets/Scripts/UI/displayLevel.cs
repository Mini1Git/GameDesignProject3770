using System.Collections;
using TMPro;
using UnityEngine;

public class displayLevel : MonoBehaviour
{
    public static displayLevel Instance;
    private TextMeshProUGUI levelDisplayText;

    [Header("Level Up Effect")]
    public float effectDuration = 0.5f;   // how long the effect lasts (seconds)
    public float shakeStrength = 12f;     // max shake distance in UI pixels
    public float punchScale = 0.4f;       // 0.4 = text pops to 140% size, then settles
    public Color flashColor = new Color(1f, 0.85f, 0.2f); // starts this color, fades back to normal

    // the "resting" look of the text, so we always know what to return to
    RectTransform textRect;
    Vector2 restPosition;
    Vector3 restScale;
    Color restColor;
    Coroutine effectRoutine;

    /// <summary>Runs once when the object is created. Sets up the singleton so only one displayLevel exists.</summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Destroy this duplicate object immediately to enforce a single instance
            Destroy(gameObject);
            return;
        }

        // Set the active instance to this object
        Instance = this;
    }

    /// <summary>
    /// Runs once before the first frame. Finds the level text, remembers its resting
    /// position/scale/color for the level-up effect, and shows the current level.
    /// </summary>
    private void Start()
    {
        levelDisplayText = gameObject.GetComponentInChildren<TextMeshProUGUI>();

        textRect = levelDisplayText.rectTransform;
        restPosition = textRect.anchoredPosition;
        restScale = textRect.localScale;
        restColor = levelDisplayText.color;

        updateLevelUI(); // show the loaded level instead of the default one (no effect on load)
    }

    /// <summary>Runs when this object is disabled. Resets the text to its resting look so it isn't left mid-shake.</summary>
    private void OnDisable()
    {
        // if we get disabled mid-effect, don't leave the text stuck off-center
        if (textRect != null) ResetVisuals();
        effectRoutine = null;
    }

    /// <summary>
    /// Updates the level number on screen, and optionally plays the level-up effect.
    /// </summary>
    /// <param name="animate">true only when the player actually levels up, so loading a save doesn't shake.</param>
    public void updateLevelUI(bool animate = false)
    {
        levelDisplayText.text = $"{LevelingSystem.Instance.currentLevel}";

        if (animate) PlayLevelUpEffect();
    }

    /// <summary>
    /// Starts the level-up effect. If one is already playing (several level ups in a row),
    /// it is stopped and restarted instead of stacking.
    /// </summary>
    void PlayLevelUpEffect()
    {
        if (!isActiveAndEnabled) return;

        // multiple level ups in a row: restart cleanly instead of stacking effects
        if (effectRoutine != null) StopCoroutine(effectRoutine);
        ResetVisuals();
        effectRoutine = StartCoroutine(LevelUpEffect());
    }

    /// <summary>
    /// Coroutine that shakes, pops and color-flashes the level text, easing back to normal
    /// over effectDuration seconds.
    /// </summary>
    /// <returns>Coroutine enumerator (yields once per frame).</returns>
    IEnumerator LevelUpEffect()
    {
        float t = 0f; // goes 0 -> 1 over effectDuration
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, effectDuration); // unscaled so it still plays if the game is paused
            float progress = Mathf.Clamp01(t);
            float fade = 1f - progress; // 1 at the start, 0 at the end: everything calms down over time

            // shake: random offset that shrinks as the effect fades
            textRect.anchoredPosition = restPosition + Random.insideUnitCircle * shakeStrength * fade;

            // pop: starts big, shrinks back to normal size
            textRect.localScale = restScale * (1f + punchScale * fade);

            // flash: starts as flashColor, blends back to the normal color
            levelDisplayText.color = Color.Lerp(flashColor, restColor, progress);

            yield return null;
        }

        ResetVisuals();
        effectRoutine = null;
    }

    /// <summary>Puts the level text back to its remembered resting position, scale and color.</summary>
    void ResetVisuals()
    {
        textRect.anchoredPosition = restPosition;
        textRect.localScale = restScale;
        levelDisplayText.color = restColor;
    }
}