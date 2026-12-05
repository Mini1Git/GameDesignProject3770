using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Base class for debuffs that change an enemy's movement speed (slow, root, etc).
/// The amount comes from spell_SO.slowMultiplier: 0.5 is half speed, 0 is a full root.
/// </summary>
public abstract class Speed_Debuff : BaseDebuff
{
    private NavMeshAgent agent;
    private float originalSpeed;
    private bool applied;

    /// <summary>
    /// Speed debuffs usually have no per-tick effect, so this does nothing by default.
    /// Override it if a speed debuff should also deal damage.
    /// </summary>
    protected override void applyDebuff(spell_SO spell) { }

    /// <summary>
    /// Returns the speed multiplier to apply. Override for a different rule than the spell's value.
    /// </summary>
    protected virtual float GetSpeedMultiplier(spell_SO spell)
    {
        return spell.slowMultiplier;
    }

    /// <summary>
    /// Saves the enemy's normal speed and applies the multiplier.
    /// </summary>
    protected override void OnActivated(spell_SO spell)
    {
        agent = enemy.GetComponent<NavMeshAgent>();
        if (agent == null) return;

        originalSpeed = agent.speed;
        agent.speed = originalSpeed * GetSpeedMultiplier(spell);
        applied = true;
    }

    /// <summary>
    /// Restores the enemy's normal speed.
    /// </summary>
    protected override void OnExpired()
    {
        if (applied && agent != null)
        {
            agent.speed = originalSpeed;
        }
        applied = false;
    }
}