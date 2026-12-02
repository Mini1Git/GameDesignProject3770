using UnityEngine;

public class enemyBase : MonoBehaviour
{
    protected GameObject player;
    protected bool aggroed = false;

    public Rigidbody2D rb;
    public Collider2D detection; 
    public int health = 10;
    public int maxHealth { get; private set; }
    private EnemyKnockback knockback;
    private AudioClip hitSound;
    private AudioClip deathSound;
    private static AudioSource enemySounds;
    protected bool IsKnockedBack => knockback != null && knockback.IsActive;
    public float aggroRange = 10f;
    public float turnSpeed = 1f;

    public int xpDrop = 0;

    protected virtual void Awake()
    {
        maxHealth = health;
        knockback = GetComponent<EnemyKnockback>();
        hitSound = Resources.Load<AudioClip>("Audio/SE/Hit");
        deathSound = Resources.Load<AudioClip>("Audio/SE/MonsterDie");
    }

    protected void OnDisable()
    {
        if (knockback != null) knockback.Cancel();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindWithTag("Player");
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.gameObject.tag == "Player")
        {
            aggroed = true;

        }
    }

    public bool takeDmg(int dmg)
    {
        if (dmg <= 0 || health <= 0 || !isActiveAndEnabled) return false;
        health -= dmg;
        if(health <= 0)
        {
            die();
        }
        else
        {
            PlayEnemySound(hitSound);
        }
        return true;
    }

    void die()
    {
        if (knockback != null) knockback.Cancel();
        LevelingSystem.Instance.gainXP(xpDrop);
        PlayEnemySound(deathSound);
        Destroy(gameObject);
    }

    private static void PlayEnemySound(AudioClip clip)
    {
        if (clip == null) return;
        if (enemySounds == null)
        {
            // The scene owns this source so a defeated enemy's sound can finish.
            enemySounds = new GameObject("Enemy Sounds").AddComponent<AudioSource>();
            enemySounds.playOnAwake = false;
        }
        enemySounds.PlayOneShot(clip);
    }
}
