using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class BossVoiceLines : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        [Range(0, 100)] public int healthPercent;
        public AudioClip voiceClip;
    }
    /// <summary>Raised whenever a voice clip starts playing.</summary>
    public event System.Action Started;
    /// <summary>True while a voice clip is still playing.</summary>
    public bool IsPlaying => speaker != null && speaker.isPlaying;
    public List<Line> voiceLines = new();
    public AudioClip phaseOne, phaseTwo, phaseThree;
    [Range(0, 1)] public float volume = .85f;
    int previous = 101;
    AudioSource speaker;
    
    public void Play(AudioClip clip)
    {
        if (speaker == null) speaker = GetComponent<AudioSource>();
        speaker.Stop();
        speaker.clip = clip;
        speaker.volume = volume;
        if (clip != null)
        {
            speaker.Play();
            Started?.Invoke();
        }
    }

    // Health only decreases. Consume all crossed thresholds, playing the lowest assigned one.
    public void Progress(int health, int maxHealth, AudioClip phase = null)
    {
        int percent = Mathf.CeilToInt(health * 100f / maxHealth);
        int lowest = previous;
        AudioClip clip = null;
        foreach (var line in voiceLines)
        {
            if (line.voiceClip == null || line.healthPercent < percent || line.healthPercent >= lowest) continue;
            lowest = line.healthPercent;
            clip = line.voiceClip;
        }
        previous = percent;
        if (phase != null || clip != null || health == 0) Play(phase != null ? phase : clip);
    }
}
