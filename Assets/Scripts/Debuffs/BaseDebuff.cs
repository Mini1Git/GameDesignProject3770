using UnityEngine;

public abstract class BaseDebuff : MonoBehaviour
{
    protected enemyBase enemy;

    [SerializeField] protected float currentBuildUp;

    public float duration = 5f;
    public float tickInterval = 0.5f;

    protected float remaining;
    private float tickTimer;
    private bool isActive;
    private spell_SO activeSpell;
    private spell_SO lastSpell;

    private GameObject spawnedEffect;
    private GameObject buildUpParticleObject;
    private ParticleSystem buildUpParticles;

    /// <summary>
    /// True once the buildup has crossed the tolerance and the debuff is actually running.
    /// </summary>
    public bool IsActive => isActive;

    /// <summary>
    /// Caches the enemy this debuff is attached to.
    /// </summary>
    private void Awake()
    {
        enemy = GetComponent<enemyBase>();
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
        else
        {
            DecayBuildUp();
            UpdateBuildUpParticles();
        }
    }

    /// <summary>
    /// Counts down the active debuff and fires ticks at the set interval.
    /// </summary>
    private void RunActive()
    {
        remaining -= Time.deltaTime;
        tickTimer += Time.deltaTime;

        while (tickTimer >= tickInterval)
        {
            tickTimer -= tickInterval;
            applyDebuff(activeSpell);
            SpawnTickEffect(activeSpell);
        }

        if (remaining <= 0f)
        {
            Destroy(this);
        }
    }

    /// <summary>
    /// Drains the hidden buildup over time and removes the component once it's empty.
    /// </summary>
    private void DecayBuildUp()
    {
        if (lastSpell == null) return;

        currentBuildUp -= lastSpell.buildUpDecayPerSecond * Time.deltaTime;

        if (currentBuildUp <= 0f)
        {
            Destroy(this);
        }
    }

    /// <summary>
    /// Scales the buildup particle emission with how close the enemy is to proccing.
    /// </summary>
    private void UpdateBuildUpParticles()
    {
        if (buildUpParticles == null || lastSpell == null) return;

        float fraction = Mathf.Clamp01(currentBuildUp / Mathf.Max(enemy.debuffTolerance, 0.01f));

        ParticleSystem.EmissionModule emission = buildUpParticles.emission;
        emission.rateOverTime = lastSpell.buildUpMaxEmissionRate * fraction;
    }

    /// <summary>
    /// Spawns the buildup particles on the enemy the first time they're needed.
    /// </summary>
    private void SpawnBuildUpParticles(spell_SO spell)
    {
        if (buildUpParticleObject != null) return;

        if (spell.buildUpParticlePrefab == null)
        {
            Debug.LogWarning($"No buildUpParticlePrefab assigned on spell asset '{spell.name}'", spell);
            return;
        }

        buildUpParticleObject = Instantiate(
            spell.buildUpParticlePrefab,
            enemy.transform.position,
            Quaternion.identity,
            enemy.transform);

        buildUpParticles = buildUpParticleObject.GetComponentInChildren<ParticleSystem>();
        FitParticlesToEnemy(buildUpParticleObject);
    }

    /// <summary>
    /// Stops the buildup particles from emitting and lets the leftover ones fade out
    /// before the object is destroyed.
    /// </summary>
    private void StopBuildUpParticles()
    {
        if (buildUpParticleObject == null) return;

        if (buildUpParticles != null)
        {
            buildUpParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        Destroy(buildUpParticleObject, 2f);
        buildUpParticleObject = null;
        buildUpParticles = null;

    }

    /// <summary>
    /// Adds buildup from a spell hit. Triggers the debuff if the tolerance is reached
    /// and no other debuff is currently active on this enemy.
    /// </summary>
    public virtual void buildUp(spell_SO spell)
    {
        lastSpell = spell;

        // Already running: a repeat hit just refreshes the duration.
        if (isActive)
        {
            remaining = duration;
            return;
        }

        currentBuildUp += spell.buildUpIncrement;
        SpawnBuildUpParticles(spell);

        if (currentBuildUp >= enemy.debuffTolerance && !OtherDebuffActive())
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
        remaining = duration;
        tickTimer = 0f;

        StopBuildUpParticles();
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
        StopBuildUpParticles();
        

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
}