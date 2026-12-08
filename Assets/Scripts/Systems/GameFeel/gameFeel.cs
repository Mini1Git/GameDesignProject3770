using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// hit freeze, camera shake, flashes and sounds
public class gameFeel : MonoBehaviour
{
    public static gameFeel Instance;

    public GameObject hitSpark;
    public GameObject deathBurst;
    public TrailRenderer swingTrail;
    public Material whiteFlash;
    public Material redFlash;
    public AudioClip hurtSound;
    public float flashTime = 0.08f;

    public float lightHitStop = 0.04f;
    public float heavyHitStop = 0.09f;
    public float hurtHitStop = 0.06f;

    public float lightShake = 0.025f;
    public float heavyShake = 0.06f;
    public float killShake = 0.04f;
    public float hurtShake = 0.05f;

    CinemachineImpulseSource impulse;
    AudioSource audioSource;

    private void Awake()
    {
        Instance = this;
        impulse = GetComponent<CinemachineImpulseSource>();
        audioSource = gameObject.AddComponent<AudioSource>();

        // in case the last scene ended in the middle of a hit freeze
        Time.timeScale = 1f;
    }

    void Start()
    {
        // the camera needs a listener to shake
        CinemachineCamera playerCamera = FindAnyObjectByType<CinemachineCamera>();
        if (playerCamera != null)
        {
            CinemachineImpulseListener listener = playerCamera.gameObject.AddComponent<CinemachineImpulseListener>();
            listener.ChannelMask = 1;
            listener.Gain = 1;
        }
    }

    public void meleeHit(Vector2 point, Vector2 direction, bool heavy)
    {
        spawn(hitSpark, point, direction);
        if (heavy)
        {
            hitStop(heavyHitStop);
            shake(direction, heavyShake);
        }
        else
        {
            hitStop(lightHitStop);
            shake(direction, lightShake);
        }
    }

    public void enemyHurt(GameObject enemy)
    {
        flash(enemy, whiteFlash);
    }

    public void enemyDied(Vector2 position)
    {
        spawn(deathBurst, position, Vector2.right);
        shake(Random.insideUnitCircle, killShake);
    }

    public void playerHurt(GameObject playerObject, Vector2 direction)
    {
        flash(playerObject, redFlash);
        playSound(hurtSound, 0.8f);
        hitStop(hurtHitStop);
        shake(direction, hurtShake);
    }

    public void flash(GameObject target, Material flashMaterial)
    {
        hitFlash targetFlash = target.GetComponent<hitFlash>();
        if (targetFlash == null) targetFlash = target.AddComponent<hitFlash>();
        targetFlash.flash(flashMaterial, flashTime);
    }

    public void shake(Vector2 direction, float strength)
    {
        if (direction == Vector2.zero) direction = Random.insideUnitCircle;
        impulse.GenerateImpulse(direction.normalized * strength);
    }

    public void hitStop(float time)
    {
        // only when the game isn't paused or already frozen
        if (Time.timeScale == 1f) StartCoroutine(freeze(time));
    }

    IEnumerator freeze(float time)
    {
        // almost stopped instead of 0, attacks get cancelled when time is fully stopped
        Time.timeScale = 0.02f;
        yield return new WaitForSecondsRealtime(time);
        if (Time.timeScale == 0.02f) Time.timeScale = 1f;
    }

    public void playSound(AudioClip clip, float volume)
    {
        if (clip == null) return;
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.PlayOneShot(clip, volume);
    }

    public void spawn(GameObject effect, Vector2 position, Vector2 direction)
    {
        if (effect == null) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Instantiate(effect, position, Quaternion.Euler(0, 0, angle));
    }
}
