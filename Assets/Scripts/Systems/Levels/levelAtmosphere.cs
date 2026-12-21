using UnityEngine;
using UnityEngine.Rendering.Universal;

// sets the player's light for this level and moves effects like dust or leaves with the player
public class levelAtmosphere : MonoBehaviour
{
    [Header("Player Light")]
    public Color lightColor = new Color(1f, 0.8f, 0.55f);
    public float lightRadius = 2f;
    public float lightInnerRadius = 0.3f;
    public float lightIntensity = 1f;

    [Header("Effects")]
    public Transform followPlayer;
    public bool caveEcho;
    public AudioReverbPreset echoType = AudioReverbPreset.Cave;

    Transform playerTransform;

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        playerTransform = playerObject.transform;
        Light2D playerLight = playerObject.GetComponentInChildren<Light2D>();
        if (playerLight != null)
        {
            playerLight.color = lightColor;
            playerLight.pointLightOuterRadius = lightRadius;
            playerLight.pointLightInnerRadius = lightInnerRadius;
            playerLight.intensity = lightIntensity;
        }

        if (caveEcho)
        {
            // echo on every sound
            AudioReverbZone echo = gameObject.AddComponent<AudioReverbZone>();
            echo.reverbPreset = echoType;
            echo.minDistance = 200f;
            echo.maxDistance = 250f;
        }
    }

    void LateUpdate()
    {
        // follow the player but don't spin with them
        if (followPlayer != null) followPlayer.position = playerTransform.position;
    }
}
