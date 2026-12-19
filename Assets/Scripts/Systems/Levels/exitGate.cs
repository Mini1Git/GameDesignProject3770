using UnityEngine;
using UnityEngine.Rendering.Universal;

// exit of a level, stays closed until open() gets called
public class exitGate : MonoBehaviour
{
    public SpriteRenderer gate;
    public Sprite openSprite;
    public Collider2D blocker;
    // scene transition, starts turned off
    public GameObject exit;
    public Light2D glow;
    public float openGlow = 2.5f;
    public ParticleSystem lightBeams;

    public void open()
    {
        gate.sprite = openSprite;
        blocker.enabled = false;
        exit.SetActive(true);
        glow.intensity = openGlow;
        lightBeams.Play();
    }
}
