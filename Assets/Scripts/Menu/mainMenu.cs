using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// Main menu. Play opens the New Game / Load Game / Back screen and Credits opens the credits.
// Both screens are in the scene so they can be changed in the editor, this only shows and hides them.
public class mainMenu : MonoBehaviour
{
    [Tooltip("Scene that New Game starts in. The tutorial's exit then leads on to caveLevel1.")]
    [SerializeField] private string newGameScene = "tutorial";

    [Header("Screens")]
    public GameObject playOptions;  // New Game / Load Game / Back
    public GameObject playButtons;  // the buttons inside playOptions, hidden while the save slots are open
    public GameObject credits;

    saveSlotMenu slotMenu;
    Button[] sceneButtons; // the main buttons (Play, Credits, Quit)

    void Awake()
    {
        // the screens start hidden, so this only finds the main buttons
        playOptions.SetActive(false);
        credits.SetActive(false);
        sceneButtons = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        // the 3 save slots, shown on top when Load Game is pressed
        slotMenu = saveSlotMenu.Create(playOptions.transform.parent);
        slotMenu.onOpened = () => playButtons.SetActive(false);
        slotMenu.onClosed = () => playButtons.SetActive(true);
    }

    void Update()
    {
        // Esc works like the Back buttons
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (slotMenu.gameObject.activeSelf) slotMenu.Back();
        else if (playOptions.activeSelf || credits.activeSelf) Back();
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

    // Credits button in the scene
    public void ShowCredits()
    {
        showSceneButtons(false);
        credits.SetActive(true);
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

    // Back on New Game / Load Game or the credits goes back to the main buttons
    public void Back()
    {
        slotMenu.Close();
        playOptions.SetActive(false);
        credits.SetActive(false);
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
