using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class enemyBase : MonoBehaviour
{
    protected GameObject player;
    protected bool aggroed = false;


    public Rigidbody2D rb;
    public Collider2D detection;
    public int health = 10;
    public int maxHealth { get; private set; }

    private EnemyKnockback knockback;
    protected MonkeyBossAttack monkeyAttack;
    private AudioClip hitSound;
    private AudioClip deathSound;
    protected bool IsKnockedBack => (knockback != null && knockback.IsActive) || IsStaggered;
    public float aggroRange = 10f;
    public float turnSpeed = 1f;

    public int xpDrop = 0;
    [System.NonSerialized] public bool suppressRewards;

    [Header("Death Animation")]
    [SerializeField, Min(1f)] private float deathGrowScale = 1.15f;
    [SerializeField, Min(0.01f)] private float deathGrowDuration = 0.08f;
    [SerializeField, Min(0.01f)] private float deathShrinkDuration = 0.25f;

    [Header("Stagger")]
    public float staggerTime = 0.35f;
    public float staggerCooldown = 1f;
    public bool IsStaggered => Time.time < staggerUntil;
    private float staggerUntil;
    private float canStaggerAt;
    private attackEnemy attack;
    private NavMeshAgent agent;

    private SpriteRenderer[] spriteRenderers;

    protected virtual void Awake()
    {
        maxHealth = health;
        knockback = GetComponent<EnemyKnockback>();
        monkeyAttack = GetComponent<MonkeyBossAttack>();
        attack = GetComponentInChildren<attackEnemy>();
        agent = GetComponent<NavMeshAgent>();
        hitSound = Resources.Load<AudioClip>("Audio/SE/Hit");
        deathSound = Resources.Load<AudioClip>("Audio/SE/MonsterDie");

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
    }

    protected void OnDisable()
    {
        if (knockback != null) knockback.Cancel();
    }

    // Variants with a telegraphed attack own movement while winding up and recovering.
    protected bool HoldForMonkeyAttack()
    {
        if (monkeyAttack == null) return false;
        if (health <= 0 || player == null) return true;
        if (IsKnockedBack)
        {
            monkeyAttack.Interrupt();
            return true;
        }
        if (!aggroed || !monkeyAttack.Tick(player)) return false;
        rb.linearVelocity = Vector2.zero;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = true;
        return true;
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
        if (collision.gameObject.tag == "Player")
        {
            aggroed = true;

        }
    }

    // makes the enemy chase the player straight away, used for enemies summoned mid-fight
    public void forceAggro()
    {
        aggroed = true;
    }

    public virtual bool takeDmg(int dmg)
    {
        if (dmg <= 0 || health <= 0 || !isActiveAndEnabled) return false;
        if (monkeyAttack != null && monkeyAttack.IsInvincible) return false; // Monkey King changing phase
        health -= dmg;
        gameFeel.Instance.enemyHurt(gameObject);
        float volume = GetDamageVolume(dmg);
        if (health <= 0)
        {
            die();
        }
        else
        {
            PlayEnemySound(hitSound, volume);
            stagger();
        }
        return true;
    }

    // stops the enemy and its attack for a moment, the cooldown stops it from being stunned forever
    void stagger()
    {
        if (staggerTime <= 0f || Time.time < canStaggerAt) return;
        staggerUntil = Time.time + staggerTime;
        canStaggerAt = staggerUntil + staggerCooldown;

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        if (attack != null) attack.cancelAttack();
    }

    void die()
    {
        if (knockback != null) knockback.Cancel();
        if (!suppressRewards)
        {
            LevelingSystem.Instance.gainXP(xpDrop);
            dropTable.dropLoot(transform.position);
        }
        PlayEnemySound(deathSound, 1f);
        gameFeel.Instance.enemyDied(transform.position);
        StartCoroutine(DeathAnimation());
    }

    private IEnumerator DeathAnimation()
    {
        // stop the enemy from moving, attacking, or being hit while it animates
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false; // also turns off its colliders
        }
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
        foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
            if (behaviour != this) behaviour.enabled = false; // stops subclass AI

        Vector3 startScale = transform.localScale;
        Color[] startColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++) startColors[i] = spriteRenderers[i].color;

        //grow slightly
        for (float t = 0f; t < deathGrowDuration; t += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(startScale, startScale * deathGrowScale, t / deathGrowDuration);
            yield return null;
        }

        //shrinks and fade out
        Vector3 peakScale = startScale * deathGrowScale;
        for (float t = 0f; t < deathShrinkDuration; t += Time.deltaTime)
        {
            float k = t / deathShrinkDuration;
            transform.localScale = Vector3.Lerp(peakScale, Vector3.zero, k);
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] == null) continue;
                Color c = startColors[i];
                c.a = Mathf.Lerp(startColors[i].a, 0f, k);
                spriteRenderers[i].color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private float GetDamageVolume(int dmg)
    {
        if (maxHealth <= 0) return 1f;
        float ratio = (float)dmg / maxHealth;
        return Mathf.Clamp(ratio, 0.4f, 1.5f);
    }

    private static void PlayEnemySound(AudioClip clip, float volume)
    {
        gameFeel.Instance.playSound(clip, volume);
    }
}
