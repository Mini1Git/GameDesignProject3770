using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;


// keep the definitions of global types in here for easy access.
public enum ElementType
{
    None, 
    Frost, 
    Fire, 
    Dark, 
    Poison, 
    Nature, 
    Summon,
    Wind,
    Lightning
}
public enum PositionType
{
    Caster, Mouse
}


public class SpellSystem : MonoBehaviour
{
	public enum AttackType
	{
		No_Move,
		Projectile
	}
    public enum LimitType
    {
        Range, 
        Timer
    }
    public enum EndType // basically, this enum is for when the projectile has completed it's limit type cycle.
    {
        Explode,
        Disappear, 
        Split
        
    }
    [Header("Movement Settings")]
	public AttackType attack_Type;
    public float speedIfProjectile = 1f;
    [Tooltip("Assign for physics-driven projectiles. Leave empty for transform movement.")]
    public Rigidbody2D projectileBody;
    public float spinDegreesPerSecond;
    
    [Header("Limit Settings")]
    [Tooltip("If the limit type is range, then modify the range variable, else modify the timer.")]
    public LimitType limit_Type;
    public float timeIfTimer = 5;
    public float rangeIfRange = 3;

    [Header("End Behaviour")]
    public EndType end_Type;
    [Header("Split Settings")]
    public GameObject splitPrefab;
    public int splitCount = 3;
    public float splitAngle = 30f;
    [Header("Explosion settings")]
    public ParticleSystem explosionParticleSystem;
    public float explosionRadius;


    [Header("Spell SO Info")]
    public spell_SO spellData;
    private float actualSpeed => attack_Type == AttackType.Projectile ? speedIfProjectile : 0f;
    
    private Coroutine limitCoroutine;
    private Vector2 startPos;
    bool hasEnded = false;
    HashSet<enemyBase> damagedEnemies = new HashSet<enemyBase>();
    
    public void Start()
    {
        startPos = transform.position;
        if (projectileBody != null && attack_Type == AttackType.Projectile)
        {
            projectileBody.linearVelocity = transform.right * actualSpeed;
            projectileBody.angularVelocity = spinDegreesPerSecond;
        }
        
        limitCoroutine = StartCoroutine(limitFunction());
        
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasEnded) return;

        Debug.Log("Spell have collided with " + collision.collider.name);
        if (collision.collider.CompareTag("Enemy"))
        {
            enemyBase enemy = collision.collider.GetComponent<enemyBase>();
            if (enemy != null)
            {
                damagedEnemies.Add(enemy);
                doSpellDamage(enemy, spellData.damage);
            }
            
        }

        // explode right where it touched
        transform.position = collision.GetContact(0).point;
        endSpell(true);
        
    }
    public void Update()
    {
        if (projectileBody == null && actualSpeed != 0)
        {
            transform.position += transform.right * actualSpeed * Time.deltaTime;
        }
        
        
    }

    IEnumerator limitFunction()
    {
        if (limit_Type == LimitType.Timer)
        {
            yield return new WaitForSeconds(timeIfTimer);
            
        }
        else if (limit_Type == LimitType.Range)
        {
            //range limit code
            while (Vector2.Distance(startPos, transform.position) < rangeIfRange)
            {
                //Debug.Log($"{Vector2.Distance(startPos, transform.position)} vs {rangeIfRange}");
                yield return null;
            }
        }
        endSpell(false);

        limitCoroutine = null;
        yield return null;
    }

    void endSpell(bool onImpact) //particle effects and visuals.
    {
        if (hasEnded) return;

        hasEnded = true;

        // leave the trail and hit effect behind
        spellVisuals visuals = GetComponent<spellVisuals>();
        if (visuals != null) visuals.finish();

        if (limitCoroutine != null)
        {
            StopCoroutine(limitCoroutine);
            limitCoroutine = null;
        }
        
            Debug.Log("Hit something!");

            switch (end_Type)
            {
                case EndType.Explode:
                    // Explosion logic
                    explode();
                    break;

                case EndType.Disappear:
                    Destroy(gameObject);
                    break;

                case EndType.Split:
                    split();
                    break;
 
            

        }
        if (!onImpact) {
            Debug.Log("DID NOT HIT ANYTHING"); // so just disappear
            
            GameObject.Destroy(gameObject);
        }
        
    }
    /// <summary>
    /// Deals the spell's damage and knockback to an enemy, then applies its element debuff.
    /// </summary>
    void doSpellDamage(enemyBase enemy, int damage)
    {
        // First do damage
        enemy.takeDmg(damage);
        applyKnockback(enemy, damage);

        // Debuffs
        switch (spellData.elementType)
        {
            case ElementType.None:
                break;

            case ElementType.Fire:
                applyElement(enemy, typeof(Burn_Debuff));
                break;

            case ElementType.Frost:
                applyElement(enemy, typeof(Frost_Debuff));
                break;

            case ElementType.Dark:
                applyElement(enemy, typeof(Dark_Debuff));
                break;

            case ElementType.Poison:
                applyElement(enemy, typeof(Poison_Debuff));
                break;

            case ElementType.Nature:
                applyElement(enemy, typeof(Nature_Debuff));
                break;

        }
    }

    /// <summary>
    /// Pushes the enemy away from the spell by a distance based on how much of its max health
    /// the hit took off.
    /// </summary>
    void applyKnockback(enemyBase enemy, int damage)
    {
        EnemyKnockback knockback = enemy.GetComponent<EnemyKnockback>();
        if (knockback == null) return;

        float distance = DamageRatioKnockback.CalculateDistance(
                                            damage,
                                            enemy.maxHealth, // your max health field
                                            spellData.knockbackMultiplier,
                                            spellData.knockbackMaxDistance);

        if (distance <= 0f) return;

        Vector2 direction = (Vector2)enemy.transform.position - (Vector2)transform.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = transform.right;
        }

        knockback.Apply(direction, distance);
    }
    /// <summary>
    /// applies the debuff
    /// </summary>
    void applyElement(enemyBase enemy, Type debuffToApply)
    {
        BaseDebuff debuff = enemy.GetComponent(debuffToApply) as BaseDebuff;

        if (debuff == null)
        {
            debuff = (BaseDebuff)enemy.gameObject.AddComponent(debuffToApply);
        }

        debuff.activateDebuff(spellData);
    }

    void split()
    {
        float angleStep = splitCount == 1 ? 0f: splitAngle * 2f / (splitCount - 1);

        for (int i = 0; i < splitCount; i++)
        {
            float angle = -splitAngle + (angleStep * i);

            Quaternion rotation = Quaternion.Euler(0, 0, angle);

            GameObject child = Instantiate(splitPrefab, transform.position, transform.rotation * rotation);
            if (child.TryGetComponent(out SpellSystem fragment)) fragment.spellData = spellData;
        }

        Destroy(gameObject);
    }
    /// <summary>
    /// this creates the explosion. if radius is 0, then whatever it hits is gonna get damaged, there won't be an AOE.
    /// </summary>
    void explode()
    {
        
        Instantiate(explosionParticleSystem, transform.position,transform.rotation);
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
        foreach (Collider2D collider in colliders)
        {
            if (collider.CompareTag("Enemy"))
            {
                enemyBase enemy = collider.GetComponent<enemyBase>();

                if (enemy != null && damagedEnemies.Add(enemy)) // using this means it will add an enemy if it's not already there and return true, otherwise false.
                {
                    doSpellDamage(enemy, spellData.damage);
                }
            }
        }
        Destroy(gameObject);
    }


    /// <summary>
    /// visual aid for explosion radius
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (end_Type != EndType.Explode)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }


}
