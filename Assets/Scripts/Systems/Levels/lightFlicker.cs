using UnityEngine;
using UnityEngine.Rendering.Universal;

// makes a light flicker like a flame, or cut out now and then like a broken lamp
public class lightFlicker : MonoBehaviour
{
    public float amount = 0.15f;
    public float speed = 6f;
    public bool broken;

    Light2D lamp;
    float startIntensity;
    float seed;
    float offTimer;

    void Start()
    {
        lamp = GetComponent<Light2D>();
        startIntensity = lamp.intensity;
        seed = Random.Range(0f, 100f);
    }

    void Update()
    {
        float flicker = (Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f) * 2f * amount;
        lamp.intensity = startIntensity * (1f + flicker);

        if (!broken) return;

        // every now and then the lamp goes dark for a moment
        offTimer -= Time.deltaTime;
        if (offTimer <= 0f && Random.value < 0.01f) offTimer = Random.Range(0.05f, 0.3f);
        if (offTimer > 0f) lamp.intensity = startIntensity * 0.1f;
    }
}
