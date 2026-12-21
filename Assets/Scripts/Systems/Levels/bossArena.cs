using System.Collections.Generic;
using UnityEngine;

// locks the player in the boss room until the boss dies
public class bossArena : MonoBehaviour
{
    // has to be different for every boss
    public string bossId = "caveMiniboss";
    public enemyBase boss;
    public fogWall entranceFog;
    // these can be left empty
    public SpriteRenderer darkness;
    public float revealTime = 1f;
    public fogWall exitFog;
    public exitGate gate;
    public itemPickup bossReward;

    [Header("Health Bar and Music")]
    public string bossName = "Cave Dweller";
    public bossHealthBar healthBarPrefab;
    [Tooltip("Looped battle music starting after the intro. Leave empty to start in silence.")]
    public AudioClip bossMusic;
    public float musicVolume = 0.5f;

    List<GameObject> arenaEnemies = new List<GameObject>();
    bool fightStarted;
    bool bossDead;
    bool silenced;
    bossHealthBar healthBar;
    AudioSource music;
    AudioClip nextMusic;
    float musicGain = 1f;

    void Start()
    {
        // enemies inside the area are part of the fight
        Collider2D area = GetComponent<Collider2D>();
        foreach (enemyBase enemy in FindObjectsByType<enemyBase>(FindObjectsSortMode.None))
        {
            if (area.OverlapPoint(enemy.transform.position))
            {
                arenaEnemies.Add(enemy.gameObject);
            }
        }

        if (saveSystem.defeatedBosses.Contains(bossId))
        {
            // boss already beaten
            DropReward();
            foreach (GameObject enemy in arenaEnemies) Destroy(enemy);
            bossDead = true;
            entranceFog.gameObject.SetActive(false);
            if (darkness != null) darkness.gameObject.SetActive(false);
            if (exitFog != null) exitFog.gameObject.SetActive(false);
            if (gate != null) gate.open();
            OnVictory(true);
            return;
        }

        foreach (GameObject enemy in arenaEnemies) enemy.SetActive(false);
        entranceFog.setSolid(false);
        if (exitFog != null) exitFog.setSolid(true);
    }

    void Update()
    {
        if (fightStarted && darkness != null && darkness.color.a > 0)
        {
            Color color = darkness.color;
            color.a = Mathf.MoveTowards(color.a, 0f, Time.deltaTime / revealTime);
            darkness.color = color;
        }

        if (fightStarted && !bossDead && (boss == null || boss.health <= 0))
        {
            bossDefeated();
        }

        if (music != null && music.clip != null)
        {
            bool fadingOut = bossDead || silenced || nextMusic != null;
            float duration = bossDead ? 2f : .2f;
            musicGain = Mathf.MoveTowards(musicGain, fadingOut ? 0f : 1f, Time.deltaTime / duration);
            music.volume = musicVolume * musicGain;
            if (fadingOut && musicGain == 0f)
            {
                music.Stop();
                if (!silenced || bossDead)
                {
                    music.clip = bossDead ? null : nextMusic;
                    nextMusic = null;
                    if (music.clip != null) music.Play();
                }
            }
            else if (!fadingOut && !music.isPlaying) music.Play(); // resume same clip after silence
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (fightStarted || bossDead || !collision.TryGetComponent(out player entrant)) return;
        GetComponent<Collider2D>().enabled = false;
        entranceFog.setSolid(true);
        if (BackgroundMusic.Instance != null) BackgroundMusic.Instance.Suspend();
        EnterArena(entrant);
    }

    protected virtual void EnterArena(player entrant) => startFight();

    /// <summary>Starts the fight. Pass false to skip the boss music so a subclass can start it later.</summary>
    protected void startFight(bool playMusic = true)
    {
        fightStarted = true;
        foreach (GameObject enemy in arenaEnemies)
        {
            if (enemy != null) enemy.SetActive(true);
        }

        healthBar = Instantiate(healthBarPrefab);
        healthBar.show(boss, bossName);

        if (playMusic) PlayMusic(bossMusic);
    }

    /// <summary>Instantly silences the boss music and keeps it silent until PlayMusic is called again.</summary>
    internal void StopMusic()
    {
        silenced = true;
        musicGain = 0f;
        if (music != null) music.Stop();
    }

    internal void PlayMusic(AudioClip clip)
    {
        if (clip == null || bossDead) return;
        silenced = false;
        if (music == null)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.clip = clip;
            music.volume = musicVolume;
            music.loop = true;
            music.Play();
        }
        else nextMusic = music.clip == clip ? null : clip;
    }

    void bossDefeated()
    {
        bossDead = true;
        saveSystem.defeatedBosses.Add(bossId);
        DropReward();
        entranceFog.clear();
        if (exitFog != null) exitFog.clear();
        if (gate != null) gate.open();
        Debug.Log("Boss defeated :D");
        Destroy(healthBar.gameObject, 2f);
        Invoke(nameof(ResumeBackgroundMusic), 2f); // wait for the boss music's 2s fade
        OnVictory(false);
    }

    /// <summary>Brings the background music back once the boss music has faded out.</summary>
    void ResumeBackgroundMusic()
    {
        if (BackgroundMusic.Instance != null) BackgroundMusic.Instance.Resume();
    }

    protected virtual void OnVictory(bool restored) { }

    void DropReward()
    {
        if (bossReward == null) return;
        Vector3 position = boss != null ? boss.transform.position : transform.position;
        itemPickup pickup = Instantiate(bossReward, position, Quaternion.identity);
        pickup.SetBossRewardId(bossId);
    }
}