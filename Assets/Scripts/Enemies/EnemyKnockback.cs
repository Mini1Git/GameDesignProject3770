using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(enemyBase))]
[DefaultExecutionOrder(-100)]
public class EnemyKnockback : MonoBehaviour
{
    [SerializeField, Min(0f)] private float defaultDistance = 0.5f;
    [SerializeField, Min(0.001f)] private float defaultDuration = 0.15f;

    private Rigidbody2D body;
    private Collider2D solid;
    private enemyBase enemy;
    private NavMeshAgent agent;
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private Vector2 direction;
    private float distance, duration, elapsed;
    private bool controlsAgent, wasStopped, wasUpdatingPosition;
    public bool IsActive { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        enemy = GetComponent<enemyBase>();
        agent = GetComponent<NavMeshAgent>();
        foreach (Collider2D collider in GetComponents<Collider2D>())
        {
            if (collider.isTrigger) continue;
            solid = collider;
            break;
        }
    }

    public void Apply(Vector2 pushDirection) => Apply(pushDirection, defaultDistance, defaultDuration);

    public void Apply(Vector2 pushDirection, float pushDistance) => Apply(pushDirection, pushDistance, defaultDuration);

    public void Apply(Vector2 pushDirection, float pushDistance, float seconds)
    {
        if (!isActiveAndEnabled || !enemy.isActiveAndEnabled || enemy.health <= 0 ||
            !(seconds > 0f) || !(pushDistance >= 0f) || float.IsInfinity(seconds) || float.IsInfinity(pushDistance)) return;

        Vector2 unit = pushDirection.normalized;
        if (pushDistance > 0f && (solid == null || !(unit.sqrMagnitude > 0f))) return;
        if (!IsActive && agent != null && agent.isActiveAndEnabled)
        {
            if (!agent.isOnNavMesh) return;
            controlsAgent = true;
            wasStopped = agent.isStopped;
            wasUpdatingPosition = agent.updatePosition;
            agent.isStopped = true;
            agent.updatePosition = false;
        }

        body.linearVelocity = Vector2.zero;
        direction = unit;
        distance = pushDistance;
        duration = seconds;
        elapsed = 0f;
        IsActive = true;
    }

    private void FixedUpdate()
    {
        if (!IsActive) return;
        if (elapsed >= duration)
        {
            Cancel();
            return;
        }

        // Integrate a linearly decreasing speed over this physics step.
        float remaining = 1f - elapsed / duration;
        elapsed = Mathf.Min(duration, elapsed + Time.fixedDeltaTime);
        float nextRemaining = 1f - elapsed / duration;
        float step = distance * (remaining * remaining - nextRemaining * nextRemaining);
        body.linearVelocity = Vector2.zero;
        if (step <= 0f) return;

        float travel = step;
        const float clearance = 0.001f;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(solid.gameObject.layer));
        solid.Cast(direction, filter, hits, step + clearance);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.distance == 0f && Vector2.Dot(solid.Distance(hit.collider).normal, direction) <= 0f) continue;
            travel = Mathf.Min(travel, Mathf.Max(0f, hit.distance - clearance));
        }

        Vector2 origin = body.position;
        if (controlsAgent)
        {
            if (!agent.isOnNavMesh) travel = 0f;
            else if (agent.Raycast(origin + direction * travel, out NavMeshHit edge))
                travel = Mathf.Min(travel, Mathf.Max(0f, Vector2.Dot((Vector2)edge.position - origin, direction) - clearance));
        }
        if (travel < step) distance = 0f; // Block movement, but finish the original timer.
        body.position = origin + direction * travel;
        if (controlsAgent && agent.isOnNavMesh) agent.nextPosition = body.position;
    }

    internal void Cancel()
    {
        if (!IsActive) return;
        IsActive = false;
        body.linearVelocity = Vector2.zero;
        if (controlsAgent)
        {
            if (agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.nextPosition = body.position;
                agent.isStopped = enemy.health <= 0 || wasStopped;
            }
            agent.updatePosition = wasUpdatingPosition;
            controlsAgent = false;
        }
    }

    private void OnDisable() => Cancel();
}
