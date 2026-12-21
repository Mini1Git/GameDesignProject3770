using UnityEngine;

/// <summary>
/// Plays looping background music for non-boss areas.
/// Fades out while a boss fight is running (see bossArena) and fades back in afterwards.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public sealed class BackgroundMusic : MonoBehaviour
{
    /// <summary>The music manager in the current scene, or null if there isn't one.</summary>
    public static BackgroundMusic Instance { get; private set; }

    [Tooltip("Music that plays when the scene starts. Leave empty for silence.")]
    public AudioClip startingMusic;
    [Range(0, 1)] public float volume = .5f;
    [Tooltip("Seconds to fade out or in when the track changes or a boss fight starts or ends.")]
    public float fadeTime = .75f;

    AudioSource source;
    AudioClip wantedClip;
    float gain = 1f;
    int suspendCount;

    /// <summary>Sets up the looping audio source and registers this as the scene's manager.</summary>
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        wantedClip = startingMusic;
        source.clip = startingMusic;
    }

    /// <summary>Clears the static reference when this manager is destroyed.</summary>
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Switches to a different background track with a crossfade through silence. Null means silence.</summary>
    public void Play(AudioClip clip)
    {
        wantedClip = clip;
    }

    /// <summary>Fades the music out and holds it silent. Calls stack, so every Suspend needs a matching Resume.</summary>
    public void Suspend()
    {
        suspendCount++;
    }

    /// <summary>Undoes one Suspend. The music fades back in once nothing is suspending it anymore.</summary>
    public void Resume()
    {
        suspendCount = Mathf.Max(0, suspendCount - 1);
    }

    /// <summary>Handles fading, swapping tracks, and starting or stopping playback.</summary>
    void Update()
    {
        bool suspended = suspendCount > 0;
        bool wrongClip = source.clip != wantedClip;
        bool fadingOut = suspended || wrongClip;

        gain = Mathf.MoveTowards(gain, fadingOut ? 0f : 1f, Time.unscaledDeltaTime / Mathf.Max(fadeTime, .01f));
        source.volume = volume * gain;

        if (fadingOut && gain > 0f) return; // wait for the fade to finish before touching playback

        if (wrongClip)
        {
            source.Stop();
            source.clip = wantedClip;
        }

        if (suspended)
        {
            if (source.isPlaying) source.Stop();
        }
        else if (source.clip != null && !source.isPlaying)
        {
            source.Play();
        }
    }
}