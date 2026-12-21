using UnityEngine;
using UnityEngine.SceneManagement;

public class mainMenu : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "caveLevel1";

    public void PlayGame()
    {
        SceneManager.LoadScene(firstLevelScene);//load level 1 when play button is pressed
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
