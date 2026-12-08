using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a subtle red vignette around the screen edges while the player's health is below
/// a threshold (30% of max by default). The vignette pulses like a heartbeat (a double thump,
/// "lub-dub", then a rest) and beats a bit stronger and faster the lower health gets.
/// Builds its own overlay canvas and texture, so it only needs to be added to any object.
/// </summary>
public class LowHealthVignette : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Show the vignette when health is below this fraction of max health.")]
    [Range(0f, 1f)] public float threshold = 0.3f;
    [Tooltip("Optional. Found by the Player tag (or any player script) if empty.")]
    public player playerScript;
    [Tooltip("TESTING: pulse all the time, at any HP. Turn off for the real game.")]
    public bool alwaysShow = false;

    [Header("Look")]
    public Color vignetteColor = new Color(0.7f, 0f, 0f, 1f);
    [Tooltip("Alpha the edges rest at between beats.")]
    [Range(0f, 1f)] public float restAlpha = 0.25f;
    [Tooltip("Extra alpha added at the peak of a beat.")]
    [Range(0f, 1f)] public float beatAlpha = 0.45f;
    [Tooltip("How far in from the edge the red reaches (0 = edges only, 1 = to the center).")]
    [Range(0.05f, 1f)] public float reach = 0.7f;

    [Header("Heartbeat")]
    [Tooltip("Beats per minute right at the threshold.")]
    public float bpmAtThreshold = 60f;
    [Tooltip("Beats per minute when health is almost 0.")]
    public float bpmNearDeath = 90f;
    [Tooltip("How quickly the vignette fades in or out when crossing the threshold.")]
    public float fadeSpeed = 3f;
    public int canvasSortingOrder = 50;

    RawImage image;
    float beatPhase;   // 0..1 through the current heartbeat
    float visibility;  // 0..1 fade in/out

    void Awake()
    {
        BuildOverlay();
    }

    void Update()
    {
        if (playerScript == null) FindPlayer();

        float healthFraction = 1f;
        if (playerScript != null && playerScript.maxHealth > 0f)
            healthFraction = Mathf.Clamp01(playerScript.health / playerScript.maxHealth);

        bool low = alwaysShow
            || (playerScript != null && playerScript.health > 0f && healthFraction < threshold);
        visibility = Mathf.MoveTowards(visibility, low ? 1f : 0f, fadeSpeed * Time.deltaTime);

        if (visibility <= 0f)
        {
            if (image.enabled) image.enabled = false;
            beatPhase = 0f; // start on a thump next time
            return;
        }
        if (!image.enabled) image.enabled = true;

        // 0 at the threshold, 1 at zero health
        float severity = threshold > 0f ? 1f - Mathf.Clamp01(healthFraction / threshold) : 1f;
        if (alwaysShow && healthFraction >= threshold) severity = 0f;
        float bpm = Mathf.Lerp(bpmAtThreshold, bpmNearDeath, severity);
        beatPhase = (beatPhase + Time.deltaTime * bpm / 60f) % 1f;

        float pulse = Heartbeat(beatPhase);
        float strength = Mathf.Lerp(0.8f, 1.15f, severity);
        float alpha = (restAlpha + beatAlpha * pulse) * strength * visibility;

        Color c = vignetteColor;
        c.a = Mathf.Clamp01(alpha);
        image.color = c;
    }

    /// <summary>
    /// Double-thump heartbeat curve over one beat: a strong "lub" at the start,
    /// a softer "dub" shortly after, then rest. Returns roughly 0..1.
    /// </summary>
    static float Heartbeat(float t)
    {
        float lub = Thump(t, 0.00f, 0.06f) + Thump(t, 1.00f, 0.06f); // wrap so the start isn't cut off
        float dub = Thump(t, 0.22f, 0.07f) * 0.65f;
        return Mathf.Clamp01(lub + dub);
    }

    // smooth bump (gaussian) centered at c with width w
    static float Thump(float t, float c, float w)
    {
        float x = (t - c) / w;
        return Mathf.Exp(-x * x);
    }

    void FindPlayer()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) playerScript = p.GetComponent<player>();
        if (playerScript == null) playerScript = FindAnyObjectByType<player>();
    }

    void BuildOverlay()
    {
        GameObject canvasGO = new GameObject("LowHealthVignetteCanvas", typeof(RectTransform), typeof(Canvas));
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;

        GameObject imgGO = new GameObject("Vignette", typeof(RectTransform), typeof(RawImage));
        imgGO.transform.SetParent(canvasGO.transform, false);
        RectTransform rt = imgGO.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        image = imgGO.GetComponent<RawImage>();
        image.texture = MakeVignetteTexture(256, reach);
        image.raycastTarget = false; // never block clicks
        image.enabled = false;
    }

    /// <summary>White texture whose alpha is 0 in the middle and ramps up toward the edges.</summary>
    static Texture2D MakeVignetteTexture(int size, float reach)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float inner = Mathf.Lerp(1.0f, 0.1f, reach); // where the red starts (distance from center)
        float outer = 1.45f;                          // fully red a bit past the corners
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, d));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
