using UnityEngine;

// sounds and particles for a spell
public class spellVisuals : MonoBehaviour
{
    public AudioClip castSound;
    public AudioClip hitSound;
    public GameObject hitEffect;
    public float hitShake = 0f;
    public ParticleSystem[] trails;

    void Start()
    {
        gameFeel.Instance.playSound(castSound, 0.6f);
    }

    public void finish()
    {
        gameFeel.Instance.playSound(hitSound, 0.8f);
        gameFeel.Instance.spawn(hitEffect, transform.position, transform.right);
        if (hitShake > 0) gameFeel.Instance.shake(transform.right, hitShake);

        // leave the trail behind so it fades out instead of disappearing
        foreach (ParticleSystem trail in trails)
        {
            trail.transform.SetParent(null);
            trail.Stop();
        }
    }
}
