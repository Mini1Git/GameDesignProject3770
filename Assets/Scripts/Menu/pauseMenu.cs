using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Esc toggles pause in gameplay levels. Pausing freezes the game (Time.timeScale = 0),
/// shows the pause menu over a semi-transparent background so the level is still visible,
/// frees the cursor, and blocks player input until the game is resumed.
/// If pauseMenuUI is left empty, a default pause menu is built at runtime.
/// </summary>
public class pauseMenu : MonoBehaviour
{
    public static bool GameIsPaused = false;

    [Tooltip("Pause menu root. Leave empty to build a default menu at runtime.")]
    public GameObject pauseMenuUI;

    [Tooltip("Background tint behind the default menu. Keep alpha low so gameplay stays visible.")]
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);

    [Tooltip("Sorting order of the default menu canvas (draws over the HUD).")]
    public int canvasSortingOrder = 100;

    CursorLockMode savedLockState;
    bool savedCursorVisible;

    void Awake()
    {
        GameIsPaused = false;
        Time.timeScale = 1f;

        if (pauseMenuUI == null) pauseMenuUI = BuildDefaultMenu();
        EnsureEventSystem();
    }

    void Start()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
    }

    void OnDestroy()
    {
        // leaving the scene while paused must not leave the next scene frozen
        if (GameIsPaused)
        {
            Time.timeScale = 1f;
            GameIsPaused = false;
        }
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (GameIsPaused)
        {
            Resume();
            return;
        }

        // Esc closes the inventory first instead of pausing on top of it
        inventoryUI inv = FindAnyObjectByType<inventoryUI>();
        if (inv != null && inv.isOpen)
        {
            inv.setOpen(false);
            return;
        }

        Pause();
    }

    public void Resume()
    {
        if (!GameIsPaused) return;

        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;

        Cursor.lockState = savedLockState;
        Cursor.visible = savedCursorVisible;
    }

    public void Pause()
    {
        if (GameIsPaused) return;

        // stop any charged melee attack so it doesn't fire on resume
        player p = FindAnyObjectByType<player>();
        if (p != null) p.GetComponent<PlayerMeleeAttack>()?.CancelAttack();

        savedLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ───────────────────────── Default UI ─────────────────────────

    static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    GameObject BuildDefaultMenu()
    {
        // canvas lives on its own child so it stays around while the menu is hidden
        GameObject canvasGO = new GameObject("PauseMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = canvasSortingOrder;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // full-screen semi-transparent background (gameplay stays visible behind it)
        GameObject root = new GameObject("PauseMenu", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvasGO.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = backgroundColor;

        // centered column
        GameObject column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup));
        column.transform.SetParent(root.transform, false);
        RectTransform colRT = column.GetComponent<RectTransform>();
        colRT.anchorMin = colRT.anchorMax = new Vector2(0.5f, 0.5f);
        colRT.sizeDelta = new Vector2(420, 360);
        VerticalLayoutGroup layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 24;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI title = MakeText(column.transform, "Title", "PAUSED", 72);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;

        MakeButton(column.transform, "ResumeButton", "Resume", Resume);
        MakeButton(column.transform, "QuitButton", "Quit", QuitGame);

        return root;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void MakeButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = 80;
        go.GetComponent<Image>().color = Color.white; // tint comes from the button's color block

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.12f, 0.14f, 0.9f);
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = new Color(0.32f, 0.32f, 0.36f, 0.95f);
        colors.pressedColor = new Color(0.06f, 0.06f, 0.07f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI tmp = MakeText(go.transform, "Text (TMP)", label, 40);
        Stretch(tmp.rectTransform);
    }
}
