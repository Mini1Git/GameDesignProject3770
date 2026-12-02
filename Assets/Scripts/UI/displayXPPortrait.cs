using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fills the portrait from the bottom as the player earns XP, like a progress bar.
/// Put this on any object in the HUD and assign the bright "fill" portrait image
/// (an Image set to Image Type = Filled).
/// </summary>
public class displayXPPortrait : MonoBehaviour
{
    [Header("References")]
    public Image fillImage; // the bright portrait that fills up (Image Type = Filled)

    [Header("Settings")]
    public float fillSpeed = 1.5f;        // minimum speed, in bars per second (1.5 = one full bar in about 0.7 seconds)
    public float maxAnimationTime = 1.2f; // big XP gains speed up so the whole animation never takes much longer than this

    // How far along the bar is overall, counting levels: 0.5 = halfway through level 1,
    // 2.25 = a quarter of the way through level 3. The whole part is the level, the decimal is the bar fill.
    // Using one continuous number means several level ups play as one fast sweep instead of
    // a slow "fill, reset, fill, reset" for each level.
    float displayedTotal;

    /// <summary>
    /// Runs once before the first frame. Syncs the bar to the player's real level and XP
    /// so loading a save doesn't animate up from empty.
    /// </summary>
    private void Start()
    {
        displayedTotal = GetTotalProgress();
        fillImage.fillAmount = displayedTotal - Mathf.Floor(displayedTotal);
    }

    /// <summary>
    /// Runs every frame. Moves the displayed progress toward the player's real progress, then
    /// shows only the decimal part on the bar. The further behind it is (like after several
    /// level ups), the faster it catches up, so it stays one quick sweep.
    /// </summary>
    private void Update()
    {
        float target = GetTotalProgress();

        // progress should never go backwards (a reload or reset); just snap to the real value
        if (displayedTotal > target) displayedTotal = target;

        float distance = target - displayedTotal;
        float speed = Mathf.Max(fillSpeed, distance / Mathf.Max(0.01f, maxAnimationTime));
        displayedTotal = Mathf.MoveTowards(displayedTotal, target, speed * Time.unscaledDeltaTime);

        // the whole number is the level, so only the decimal part is drawn on the bar
        fillImage.fillAmount = displayedTotal - Mathf.Floor(displayedTotal);
    }

    /// <summary>Overall progress counting levels, e.g. 2.25 means a quarter of the way through level 3.</summary>
    /// <returns>(currentLevel - 1) plus the progress toward the next level.</returns>
    float GetTotalProgress()
    {
        return (LevelingSystem.Instance.currentLevel - 1) + GetXPProgress();
    }

    /// <summary>How close the player is to the next level, from 0 (just leveled) to 1 (about to level).</summary>
    /// <returns>XP progress toward the next level, clamped between 0 and 1.</returns>
    float GetXPProgress()
    {
        LevelingSystem leveling = LevelingSystem.Instance;
        if (leveling.xpToNextLVL <= 0) return 0f;
        return Mathf.Clamp01((float)leveling.currentXP / leveling.xpToNextLVL);
    }
}