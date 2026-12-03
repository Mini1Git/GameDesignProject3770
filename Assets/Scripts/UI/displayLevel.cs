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

    [Header("Level Up Sound")]
    public AudioClip levelUpSound;                 // drag your level-up sound file here
    [Range(0f, 1f)] public float soundVolume = 1f;
    public float minSoundInterval = 0.15f;         // stops a multi-level gain from stacking into one loud blast
    [Range(0f, 0.5f)] public float pitchVariation = 0.1f; // 0.1 = each play is randomly 10% lower to 10% higher pitch (0 = always the same)

    AudioSource audioSource;
    float lastSoundTime = -999f;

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

        // use an AudioSource already on this object, or add one so you don't have to set it up
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D sound, so it's the same volume no matter where the camera is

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

        PlayLevelUpSound();

        // multiple level ups in a row: restart cleanly instead of stacking effects
        if (effectRoutine != null) StopCoroutine(effectRoutine);
        ResetVisuals();
        effectRoutine = StartCoroutine(LevelUpEffect());
    }

    /// <summary>
    /// Plays the level-up sound once at a slightly random pitch. Skipped if no clip is assigned,
    /// or if one just played (within minSoundInterval), so gaining several levels at once
    /// doesn't stack sounds.
    /// </summary>
    void PlayLevelUpSound()
    {
        if (levelUpSound == null || audioSource == null) return;
        if (Time.unscaledTime - lastSoundTime < minSoundInterval) return;

        lastSoundTime = Time.unscaledTime;

        // pitch is set on the AudioSource, so it applies to the sound we're about to play.
        // 1 = normal pitch; above 1 = higher and faster, below 1 = lower and slower.
        audioSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        audioSource.PlayOneShot(levelUpSound, soundVolume);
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