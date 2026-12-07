using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Makes sure every gameplay level (any scene with a player in it) has the Esc pause menu
/// and the low-health vignette, without having to add them to each scene by hand.
/// Scenes that already contain a pauseMenu or LowHealthVignette keep their own.
/// Menus (no player) are skipped.
/// </summary>
public static class GameplayOverlayBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Object.FindAnyObjectByType<player>() == null) return; // not a gameplay level

        if (Object.FindAnyObjectByType<pauseMenu>(FindObjectsInactive.Include) == null)
            new GameObject("PauseMenu (auto)").AddComponent<pauseMenu>();

        if (Object.FindAnyObjectByType<LowHealthVignette>(FindObjectsInactive.Include) == null)
            new GameObject("LowHealthVignette (auto)").AddComponent<LowHealthVignette>();
    }
}
