using UnityEngine;

public abstract class BaseDebuff : MonoBehaviour
{
    protected enemyBase enemy;

    [SerializeField] protected float currentBuildUp;


    protected float remaining;
    private float tickTimer;
    private bool isActive;
    private spell_SO activeSpell;
    private GameObject spawnedEffect;

    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;


    /// <summary>
    /// Caches the enemy this debuff is attached to.
    /// </summary>
    private void Awake()
    {
        enemy = GetComponent<enemyBase>();

        spriteRenderers = enemy.GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalColors[i] = spriteRenderers[i].color;
        }
    }

    /// <summary>
    /// Changes the enemy's sprite colour to the debuff colour.
    /// </summary>
    private void ApplyDebuffColor(Color color)
    {
        foreach (SpriteRenderer sr in spriteRenderers)
        {
            sr.color = color;
        }
    }

    /// <summary>
    /// Runs the active debuff, or fades the hidden buildup if it hasn't triggered yet.
    /// </summary>
    private void Update()
    {
        if (isActive)
        {
            RunActive();
        }
        
    }

    /// <summary>
    /// Counts down the active debuff and fires ticks at the set interval.
    /// </summary>
    private void RunActive()
    {
        remaining -= Time.deltaTime;
        tickTimer += Time.deltaTime;

        if (activeSpell.tickEffect)
        {
            while (tickTimer >= activeSpell.tickInterval)
            {
                tickTimer -= activeSpell.tickInterval;
                applyDebuff(activeSpell);
                SpawnTickEffect(activeSpell);
            }
        }

        if (remaining <= 0f)
        {
            Destroy(this);
        }
    }



    /// <summary>
    /// Triggers the debuff
    /// and no other debuff is currently active on this enemy.
    /// // basically let the debuff timer run its course if alr active.
    /// </summary>
    public virtual void activateDebuff(spell_SO spell)
    { 

        
        if (isActive)
        {
            return; 
        }



        if (!OtherDebuffActive())
        {
            Activate(spell);
        }
    }

    /// <summary>
    /// Checks whether a different debuff on this enemy is already active.
    /// </summary>
    private bool OtherDebuffActive()
    {
        foreach (BaseDebuff other in enemy.GetComponents<BaseDebuff>())
        {
            if (other != this && other.isActive)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Switches from buildup mode to active mode, resets timers, and stops the buildup particles.
    /// The proc effect is now spawned on each tick instead of here.
    /// </summary>
    private void Activate(spell_SO spell)
    {
        isActive = true;
        activeSpell = spell;
        remaining = spell.debuffDuration;
        tickTimer = 0f;

        ApplyDebuffColor(spell.debuffTint);

        OnActivated(spell);
    }

    /// <summary>
    /// Spawns one copy of the proc effect on the enemy and cleans it up after a short delay.
    /// </summary>
    private void SpawnTickEffect(spell_SO spell)
    {
        if (spell.debuffEffectPrefab == null) return;

        GameObject effect = Instantiate(
            spell.debuffEffectPrefab,
            enemy.transform.position,
            Quaternion.identity,
            enemy.transform);

        FitParticlesToEnemy(effect); // only if you added this helper

        Destroy(effect, 2f);
    }

    /// <summary>
    /// Cleans up any effects when this debuff goes away.
    /// </summary>
    private void OnDestroy()
    {
        if (isActive)
        {
            OnExpired();

            // Restore original sprite colours
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = originalColors[i];
            }
        }

        if (spawnedEffect != null)
        {
            Destroy(spawnedEffect);
        }
    }

    /// <summary>
    /// What should happen per tick. Implemented by each debuff type.
    /// </summary>
    protected abstract void applyDebuff(spell_SO spell);

    /// <summary>
    /// Sets the shape radius of every particle system in an effect to match the enemy's collider,
    /// so the effect covers the enemy instead of using the prefab's default size.
    /// </summary>
    private void FitParticlesToEnemy(GameObject effect)
    {
        if (effect == null) return;

        Collider2D col = enemy.GetComponent<Collider2D>();
        if (col == null) return;

        float radius = Mathf.Min(col.bounds.extents.x, col.bounds.extents.y);

        foreach (ParticleSystem ps in effect.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.radius = radius;
        }
    }

    /// <summary>
    /// Called once when the debuff starts running. Override to apply a lasting effect.
    /// </summary>
    protected virtual void OnActivated(spell_SO spell) { }

    /// <summary>
    /// Called once when a running debuff ends for any reason. Override to undo the effect.
    /// </summary>
    protected virtual void OnExpired() { }
}