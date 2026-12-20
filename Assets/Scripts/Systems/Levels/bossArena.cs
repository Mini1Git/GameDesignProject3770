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

    [Header("Health Bar and Music")]
    public string bossName = "Cave Dweller";
    public bossHealthBar healthBarPrefab;
    // leave empty for no music
    public AudioClip bossMusic;
    public float musicVolume = 0.5f;

    List<GameObject> arenaEnemies = new List<GameObject>();
    bool fightStarted;
    bool bossDead;
    bossHealthBar healthBar;
    AudioSource music;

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
            foreach (GameObject enemy in arenaEnemies) Destroy(enemy);
            bossDead = true;
            entranceFog.gameObject.SetActive(false);
            if (darkness != null) darkness.gameObject.SetActive(false);
            if (exitFog != null) exitFog.gameObject.SetActive(false);
            if (gate != null) gate.open();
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

        if (bossDead && music != null)
        {
            music.volume = Mathf.MoveTowards(music.volume, 0f, musicVolume / 2f * Time.deltaTime);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (fightStarted || bossDead || collision.GetComponent<player>() == null) return;

        startFight();
    }

    void startFight()
    {
        fightStarted = true;
        // turn off the area so it doesn't destroy the king's knives
        GetComponent<Collider2D>().enabled = false;
        entranceFog.setSolid(true);
        foreach (GameObject enemy in arenaEnemies)
        {
            if (enemy != null) enemy.SetActive(true);
        }

        healthBar = Instantiate(healthBarPrefab);
        healthBar.show(boss, bossName);

        if (bossMusic != null)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.clip = bossMusic;
            music.volume = musicVolume;
            music.loop = true;
            music.Play();
        }
    }

    void bossDefeated()
    {
        bossDead = true;
        saveSystem.defeatedBosses.Add(bossId);
        entranceFog.clear();
        if (exitFog != null) exitFog.clear();
        if (gate != null) gate.open();
        Debug.Log("Boss defeated :D");
        Destroy(healthBar.gameObject, 2f);
    }
}
