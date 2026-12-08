using UnityEngine;

public class attackEnemy : MonoBehaviour
{
    public int damage = 1;
    public float cooldown = 0f;
    [SerializeField] private Animator armMotion;
    [SerializeField, Min(0.1f)] private float swingSpeed = 1f;
    private float currCooldown = 0f;
    private Animator animator;
    private Quaternion inverseRestRotation;
    private Collider2D strikeCollider;
    private bool hitThisSwing;
    private bool playerInside = false;
    private player playerScript;
    private enemyBase owner;

    void Awake()
    {
        animator = armMotion != null ? armMotion : GetComponent<Animator>();
        owner = GetComponentInParent<enemyBase>();
        if (armMotion == null) return;
        armMotion.speed = swingSpeed;
        inverseRestRotation = Quaternion.Inverse(armMotion.transform.localRotation);
        strikeCollider = GetComponent<Collider2D>();
    }

    void FixedUpdate()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool swinging = state.IsName("Swing");
        bool striking = swinging && state.normalizedTime >= 0.4f && state.normalizedTime <= 0.7f;

        if (armMotion == null)
        {
            if (striking && playerInside && !hitThisSwing && playerScript != null)
            {
                hitThisSwing = true;
                playerScript.takeDmg(damage, transform);
            }
            return;
        }
        transform.localRotation = armMotion.transform.localRotation * inverseRestRotation;
        strikeCollider.enabled = !hitThisSwing && striking;
    }

    void Update()
    {
        if (currCooldown > 0f)
        {
            currCooldown -= Time.deltaTime;
        }
    }

    public void doAttack()
    {
        if (owner != null && owner.IsStaggered) return;

        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Idle") && !animator.IsInTransition(0) && currCooldown <= 0)
        {
            hitThisSwing = false;
            animator.SetTrigger("Swing");
            currCooldown = cooldown;
        }
    }

    public void cancelAttack()
    {
        animator.ResetTrigger("Swing");
        if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Swing")) return;
        animator.Play("Idle", 0, 0f);
        hitThisSwing = true;
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (armMotion != null)
        {
            if (!strikeCollider.enabled || hitThisSwing) return;
            player target = collision.GetComponentInParent<player>();
            if (target == null) return;
            hitThisSwing = true;
            target.takeDmg(damage, transform);
            return;
        }
        if (collision.CompareTag("Player"))
        {
            //keep track if player is inside the attack range
            playerInside = true;
            playerScript = collision.GetComponent<player>();

            // swings only hurt during the strike, the bat hurts on touch
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName("Idle") && !state.IsName("Swing"))
            {
                playerScript.takeDmg(damage, transform);
            }
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInside = false;
            playerScript = null;
        }
    }
}
