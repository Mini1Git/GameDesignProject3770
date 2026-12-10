using UnityEngine;

// Rusher is fast and strong but stupid, it rotates and rushes towards player without concern for pathfinding
// for rushers, make sure to freeze Y rotation in RigidBody or it can get stuck on walls

public class enemyRusher : enemyBase
{

    public float speed = 5f;
    public Collider2D attackArea;
    [SerializeField] private float facingAngleOffset;

    // Update is called once per frame
    void Update()
    {
        
    }

    void FixedUpdate()
    {

        if (aggroed)
        {
            // makes enemy face where its going
            Vector2 direction = player.transform.position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + facingAngleOffset;
            Quaternion targetRotation = Quaternion.Euler(0, 0, angle);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                180f * Time.deltaTime * turnSpeed
            );

            if (!IsKnockedBack)
            {
                Vector2 forward = Quaternion.Euler(0f, 0f, -facingAngleOffset) * transform.right;
                rb.linearVelocity = forward * speed;
            }

            if (Vector2.Distance(player.transform.position, transform.position) > aggroRange)
            {
                aggroed = false;
            }
        }
        else if (!IsKnockedBack)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }
}
