using UnityEngine;
using UnityEngine.Rendering.Universal;

// fades a light out, used for explosions
public class lightFlash : MonoBehaviour
{
    public float fadeTime = 0.3f;

    Light2D flashLight;
    float startIntensity;
    float timer;

    void Start()
    {
        flashLight = GetComponent<Light2D>();
        startIntensity = flashLight.intensity;
    }

    void Update()
    {
        timer += Time.deltaTime;
        flashLight.intensity = Mathf.Lerp(startIntensity, 0f, timer / fadeTime);
    }
}
