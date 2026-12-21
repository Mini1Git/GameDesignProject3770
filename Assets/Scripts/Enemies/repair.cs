using System.Collections.Generic;
using UnityEngine;

// A medic repairs one injured ally per pulse. Solid scenery blocks the link.
[RequireComponent(typeof(enemyBase))]
public sealed class repair : MonoBehaviour
{
    [SerializeField, Min(1)] int amount = 10;
    [SerializeField, Min(0.1f)] float cooldown = 4f;
    [SerializeField, Min(0.1f)] float range = 1.45f;
    [SerializeField] SpriteRenderer repairIcon;

    readonly List<Collider2D> nearby = new();
    readonly List<RaycastHit2D> hits = new();
    enemyBase owner;
    float nextPulse;

    void Awake()
    {
        owner = GetComponent<enemyBase>();
        nextPulse = Time.time + cooldown;
        repairIcon.enabled = false;
    }

    void Update()
    {
        if (Time.time < nextPulse || owner.IsStaggered || owner.health <= 0) return;

        nextPulse = Time.time + cooldown;
        Physics2D.OverlapCircle(transform.position, range, ContactFilter2D.noFilter, nearby);
        enemyBase target = null;
        int missing = 0;
        foreach (var body in nearby)
        {
            if (body.isTrigger || !body.TryGetComponent(out enemyBase ally) || ally == owner ||
                !ally.isActiveAndEnabled || ally.health <= 0 || ally.maxHealth - ally.health <= missing) continue;

            Physics2D.Linecast(transform.position, ally.transform.position, ContactFilter2D.noFilter, hits);
            if (hits.Exists(hit => !hit.collider.isTrigger && hit.rigidbody == null)) continue;
            target = ally;
            missing = ally.maxHealth - ally.health;
        }

        if (target == null) return;
        target.health += Mathf.Min(amount, missing);
        repairIcon.transform.position = target.transform.position + Vector3.up * 0.25f;
        repairIcon.transform.rotation = Quaternion.identity;
        repairIcon.enabled = true;
        Invoke(nameof(HideIcon), 0.4f);
    }

    void HideIcon() => repairIcon.enabled = false;

    void OnDisable()
    {
        CancelInvoke();
        HideIcon();
    }
}
