using UnityEngine;

// turns the music down by the music volume from the pause menu (saved with PlayerPrefs)
// the music scripts set their volume every frame, so this runs after them in LateUpdate
public class musicVolume : MonoBehaviour
{
    const string key = "musicVolume";

    // made once when the game starts and kept between scenes
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void create()
    {
        GameObject go = new GameObject("musicVolume");
        go.AddComponent<musicVolume>();
        DontDestroyOnLoad(go);
    }

    public static float get()
    {
        return PlayerPrefs.GetFloat(key, 1f);
    }

    public static void set(float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    void LateUpdate()
    {
        float volume = get();

        if (BackgroundMusic.Instance != null)
        {
            BackgroundMusic.Instance.GetComponent<AudioSource>().volume *= volume;
        }

        // boss music is the looping sound on the boss arena
        foreach (bossArena arena in FindObjectsByType<bossArena>(FindObjectsSortMode.None))
        {
            foreach (AudioSource source in arena.GetComponents<AudioSource>())
            {
                if (source.loop) source.volume *= volume;
            }
        }

        // the lab boss plays its intro and phase music through its voice speaker
        foreach (BossVoiceLines voice in FindObjectsByType<BossVoiceLines>(FindObjectsSortMode.None))
        {
            voice.GetComponent<AudioSource>().volume = voice.volume * volume;
        }
    }
}
