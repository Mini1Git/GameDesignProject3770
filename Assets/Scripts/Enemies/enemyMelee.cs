using UnityEngine;

// Melee is standard enemy role, moderate speed uses navmesh ai pathfinding towards player so it doesn't get stuck

public class enemyMelee : enemyBase
{

    private UnityEngine.AI.NavMeshAgent navAgent;
    [SerializeField] protected float facingAngleOffset;

    protected override void Awake()
    {
        base.Awake();
        navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();

        navAgent.updateRotation = false;
        navAgent.updateUpAxis = false;
    }

    protected virtual void FixedUpdate()
    {
        if (HoldForMonkeyAttack()) return;
        if (!aggroed || player == null || !navAgent.isOnNavMesh) return;
        Vector2 toPlayer = player.transform.position - transform.position;
        if (toPlayer.magnitude > aggroRange)
        {
            navAgent.ResetPath();
            aggroed = false;
            return;
        }
        bool inReach = toPlayer.magnitude <= navAgent.stoppingDistance;
        if (!IsKnockedBack)
        {
            navAgent.isStopped = inReach;
            if (!inReach) navAgent.destination = player.transform.position;
        }
        Vector2 direction = inReach || IsKnockedBack ? toPlayer : (Vector2)navAgent.velocity;
        if (direction.sqrMagnitude < 0.0001f) direction = toPlayer;
        if (direction.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + facingAngleOffset;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.Euler(0, 0, angle), 180f * Time.fixedDeltaTime * turnSpeed);
    }
}
