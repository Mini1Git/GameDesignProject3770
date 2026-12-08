using UnityEngine;
using UnityEngine.Rendering.Universal;

// changes the player's light for the cave and adds dust and echo
public class caveAtmosphere : MonoBehaviour
{
    [Header("Player Light")]
    public Color lightColor = new Color(1f, 0.8f, 0.55f);
    public float lightRadius = 2f;
    public float lightInnerRadius = 0.3f;
    public float lightIntensity = 1f;

    [Header("Dust")]
    public Transform dust;

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        Light2D playerLight = playerObject.GetComponentInChildren<Light2D>();
        playerLight.color = lightColor;
        playerLight.pointLightOuterRadius = lightRadius;
        playerLight.pointLightInnerRadius = lightInnerRadius;
        playerLight.intensity = lightIntensity;

        // the dust floats around the player wherever they go
        if (dust != null) dust.SetParent(playerObject.transform, false);

        // every sound in the level gets a cave echo
        AudioReverbZone echo = gameObject.AddComponent<AudioReverbZone>();
        echo.reverbPreset = AudioReverbPreset.Cave;
        echo.minDistance = 200f;
        echo.maxDistance = 250f;
    }
}
