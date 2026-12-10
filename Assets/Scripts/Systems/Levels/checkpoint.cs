using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// cabbage checkpoint, press E to eat it
public class checkpoint : MonoBehaviour
{
    // cabbages further into the level need a bigger number
    public int order = 1;
    public SpriteRenderer cabbage;
    public Sprite eatenSprite;
    public Light2D glow;
    public float eatenGlow = 1.4f;
    public GameObject prompt;
    public AudioClip chimeSound;
    public float floatHeight = 0.03f;
    public float floatSpeed = 2f;

    player nearbyPlayer;
    Vector3 cabbageStart;
    bool eaten;

    void Start()
    {
        cabbageStart = cabbage.transform.localPosition;
        prompt.SetActive(false);

        if (saveSystem.isCheckpointEaten(order)) showEaten();

        // respawn here after dying
        if (saveSystem.isLatestCheckpoint(order))
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            playerObject.transform.position = transform.position + Vector3.down * 0.3f;
        }
    }

    void Update()
    {
        // float up and down
        cabbage.transform.localPosition = cabbageStart + Vector3.up * Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        if (nearbyPlayer == null || pauseMenu.GameIsPaused || !nearbyPlayer.canAct) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            eat();
        }
    }

    void eat()
    {
        nearbyPlayer.health = nearbyPlayer.maxHealth;
        Mana_System.Instance.Mana = nearbyPlayer.maxMana;
        Stamina_System.Instance.Stamina = nearbyPlayer.maxStamina;

        if (eaten) return;

        showEaten();
        gameFeel.Instance.playSound(chimeSound, 1f);
        saveSystem.eatCheckpoint(order);
        saveSystem.save();
    }

    void showEaten()
    {
        eaten = true;
        cabbage.sprite = eatenSprite;
        glow.intensity = eatenGlow;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        player playerScript = collision.GetComponent<player>();
        if (playerScript == null) return;

        nearbyPlayer = playerScript;
        prompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        player playerScript = collision.GetComponent<player>();
        if (playerScript == null || playerScript != nearbyPlayer) return;

        nearbyPlayer = null;
        prompt.SetActive(false);
    }
}
