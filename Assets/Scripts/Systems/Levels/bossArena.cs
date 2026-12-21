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
            bool fadingOut = bossDead || nextMusic != null;
            float duration = bossDead ? 2f : .2f;
            musicGain = Mathf.MoveTowards(musicGain, fadingOut ? 0f : 1f, Time.deltaTime / duration);
            music.volume = musicVolume * musicGain;
            if (fadingOut && musicGain == 0f)
            {
                music.Stop();
                music.clip = bossDead ? null : nextMusic;
                nextMusic = null;
                if (music.clip != null) music.Play();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (fightStarted || bossDead || !collision.TryGetComponent(out player entrant)) return;
        GetComponent<Collider2D>().enabled = false;
        entranceFog.setSolid(true);
        EnterArena(entrant);
    }

    protected virtual void EnterArena(player entrant) => startFight();

    protected void startFight()
    {
        fightStarted = true;
        foreach (GameObject enemy in arenaEnemies)
        {
            if (enemy != null) enemy.SetActive(true);
        }

        healthBar = Instantiate(healthBarPrefab);
        healthBar.show(boss, bossName);

        PlayMusic(bossMusic);
    }

    internal void PlayMusic(AudioClip clip)
    {
        if (clip == null || bossDead) return;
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
        OnVictory(false);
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
