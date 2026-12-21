using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Esc toggles pause in gameplay levels. Pausing freezes the game (Time.timeScale = 0),
/// shows the pause menu over a semi-transparent background so the level is still visible,
/// frees the cursor, and blocks player input until the game is resumed.
/// The menu (Resume, Save, Load, Quit) is built from code at runtime, so every level gets the same one.
/// </summary>
public class pauseMenu : MonoBehaviour
{
    public static bool GameIsPaused = false;

    [Tooltip("Old hand-made pause menu. If one is set it gets hidden, because the menu is now built from code (it has the Save and Load buttons).")]
    public GameObject pauseMenuUI;

    [Tooltip("Background tint behind the default menu. Keep alpha low so gameplay stays visible.")]
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);

    [Tooltip("Sorting order of the default menu canvas (draws over the HUD).")]
    public int canvasSortingOrder = 100;

    CursorLockMode savedLockState;
    bool savedCursorVisible;
    saveSlotMenu slotMenu;
    GameObject buttonColumn; // PAUSED title + Resume/Save/Load/Quit

    void Awake()
    {
        GameIsPaused = false;
        Time.timeScale = 1f;

        // an old hand-made menu has no Save/Load buttons, so hide it and use the built one instead
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        pauseMenuUI = BuildDefaultMenu();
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
            // Esc on the save/load screen goes back to the pause menu first
            if (slotMenu != null && slotMenu.gameObject.activeSelf) slotMenu.Back();
            else Resume();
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

        slotMenu.Close();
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

        slotMenu.Close();
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
    }

    public void OpenSaveMenu()
    {
        slotMenu.OpenSave();
    }

    public void OpenLoadMenu()
    {
        slotMenu.OpenLoad();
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
        Canvas canvas = menuUI.MakeCanvas(transform, "PauseMenuCanvas", canvasSortingOrder);

        // full-screen semi-transparent background (gameplay stays visible behind it)
        GameObject root = menuUI.MakePanel(canvas.transform, "PauseMenu", backgroundColor);

        // centered column
        Transform column = menuUI.MakeColumn(root.transform, "Column", 420, 680);
        buttonColumn = column.gameObject;
        menuUI.MakeTitle(column, "PAUSED");
        menuUI.MakeButton(column, "ResumeButton", "Resume", Resume);
        menuUI.MakeButton(column, "SaveButton", "Save", OpenSaveMenu);
        menuUI.MakeButton(column, "LoadButton", "Load", OpenLoadMenu);
        menuUI.MakeText(column, "MusicLabel", "Music Volume", 32);
        menuUI.MakeSlider(column, "MusicSlider", musicVolume.get(), musicVolume.set);
        menuUI.MakeButton(column, "QuitButton", "Quit", QuitGame);

        // save/load slot screen sits on top of the buttons when opened
        slotMenu = saveSlotMenu.Create(root.transform);
        slotMenu.onOpened = () => buttonColumn.SetActive(false);
        slotMenu.onClosed = () => buttonColumn.SetActive(true);

        return root;
    }
}
