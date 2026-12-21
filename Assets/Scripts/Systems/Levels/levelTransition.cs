using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// fades to black between levels and shows the name of the area when you get to a new one
public class levelTransition : MonoBehaviour
{
    public Image black;
    public TMP_Text title;
    public float fadeTime = 0.5f;
    public float titleTime = 2.5f;
    // each scene and the name shown when you get there
    public string[] sceneNames;
    public string[] areaNames;

    static levelTransition instance;
    string lastScene = "";
    bool loading;

    // made once when the game starts, it stays between scenes
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void create()
    {
        instance = Instantiate(Resources.Load<levelTransition>("levelTransition"));
        DontDestroyOnLoad(instance.gameObject);
    }

    void Start()
    {
        SceneManager.sceneLoaded += onSceneLoaded;
        onSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= onSceneLoaded;
    }

    // use this instead of SceneManager.LoadScene to fade out first
    public static void loadScene(string sceneName)
    {
        if (instance == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }
        instance.StartCoroutine(instance.fadeOut(sceneName));
    }

    IEnumerator fadeOut(string sceneName)
    {
        if (loading) yield break;
        loading = true;
        yield return fade(0f, 1f);
        SceneManager.LoadScene(sceneName);
    }

    void onSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        loading = false;
        StopAllCoroutines();
        StartCoroutine(fade(1f, 0f));

        // the name only shows when it's a new level, not after dying
        if (scene.name != lastScene) StartCoroutine(showTitle(areaName(scene.name)));
        lastScene = scene.name;
    }

    string areaName(string sceneName)
    {
        for (int i = 0; i < sceneNames.Length && i < areaNames.Length; i++)
        {
            if (sceneNames[i] == sceneName) return areaNames[i];
        }
        return "";
    }

    IEnumerator fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            setAlpha(black, Mathf.Lerp(from, to, t / fadeTime));
            yield return null;
        }
        setAlpha(black, to);
    }

    IEnumerator showTitle(string text)
    {
        setAlpha(title, 0f);
        if (text == "") yield break;

        title.text = text;
        yield return new WaitForSecondsRealtime(fadeTime);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            setAlpha(title, t);
            yield return null;
        }
        setAlpha(title, 1f);
        yield return new WaitForSecondsRealtime(titleTime);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime)
        {
            setAlpha(title, t);
            yield return null;
        }
        setAlpha(title, 0f);
    }

    void setAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
