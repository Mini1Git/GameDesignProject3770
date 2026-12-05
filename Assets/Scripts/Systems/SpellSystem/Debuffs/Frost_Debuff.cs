using UnityEngine;
using UnityEngine.AI;

public class Frost_Debuff : BaseDebuff
{
    private NavMeshAgent agent;
    private float originalSpeed;
    private bool slowed;

    /// <summary>
    /// Frost doesn't deal tick damage, the slow is the whole effect.
    /// </summary>
    protected override void applyDebuff(spell_SO spell) { }

    /// <summary>
    /// Slows the enemy's NavMeshAgent, remembering its normal speed.
    /// </summary>
    protected override void OnActivated(spell_SO spell)
    {
        agent = enemy.GetComponent<NavMeshAgent>();
        if (agent == null) return;

        originalSpeed = agent.speed;

        agent.speed = originalSpeed * spell.slowMultiplier;

        

        slowed = true;
    }


    /// <summary>
    /// Restores the enemy's original speed.
    /// </summary>
    protected override void OnExpired()
    {
        if (slowed && agent != null)
        {
            agent.speed = originalSpeed;
        }
        slowed = false;
    }
}