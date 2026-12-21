using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Main menu. Play opens a small screen with New Game / Load Game / Back (built from code,
// so the scene only needs the Play and Quit buttons).
public class mainMenu : MonoBehaviour
{
    [Tooltip("Scene that New Game starts in. The tutorial's exit then leads on to caveLevel1.")]
    [SerializeField] private string newGameScene = "tutorial";

    [Tooltip("Tint behind the New Game / Load Game buttons, so the menu background still shows through.")]
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.7f);

    GameObject playOptions;
    saveSlotMenu slotMenu;
    Button[] sceneButtons; // the Play and Quit buttons already in the scene

    void Awake()
    {
        // remember the scene's own buttons (Play, Quit) before adding ours
        sceneButtons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        Canvas canvas = menuUI.MakeCanvas(transform, "PlayOptionsCanvas", 50);

        // New Game / Load Game / Back
        playOptions = menuUI.MakePanel(canvas.transform, "PlayOptions", backgroundColor);
        Transform column = menuUI.MakeColumn(playOptions.transform, "Column", 420, 420);
        GameObject playButtons = column.gameObject;
        menuUI.MakeTitle(column, "PLAY");
        menuUI.MakeButton(column, "NewGameButton", "New Game", NewGame);
        menuUI.MakeButton(column, "LoadGameButton", "Load Game", LoadGame);
        menuUI.MakeButton(column, "BackButton", "Back", Back);
        playOptions.SetActive(false);

        // the 3 save slots, shown on top when Load Game is pressed
        slotMenu = saveSlotMenu.Create(canvas.transform);
        slotMenu.onOpened = () => playButtons.SetActive(false);
        slotMenu.onClosed = () => playButtons.SetActive(true);
    }

    void Update()
    {
        // Esc works like the Back buttons
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (slotMenu.gameObject.activeSelf) slotMenu.Back();
        else if (playOptions.activeSelf) Back();
    }

    void showSceneButtons(bool show)
    {
        foreach (Button button in sceneButtons)
        {
            if (button != null) button.gameObject.SetActive(show);
        }
    }

    // Play button in the scene
    public void PlayGame()
    {
        showSceneButtons(false);
        playOptions.SetActive(true);
    }

    // starts a fresh game in the tutorial with nothing saved
    public void NewGame()
    {
        saveSystem.newGame(newGameScene);
    }

    // shows the save slots, picking one loads where the player last saved
    public void LoadGame()
    {
        slotMenu.OpenLoad();
    }

    // Back on New Game / Load Game goes back to Play / Quit
    public void Back()
    {
        slotMenu.Close();
        playOptions.SetActive(false);
        showSceneButtons(true);
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;//stop play mode when testing in the editor
#else
        Application.Quit();
#endif
    }
}
