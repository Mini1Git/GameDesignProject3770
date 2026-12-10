using UnityEngine;

public class attackEnemy : MonoBehaviour
{
    public int damage = 1;
    public float cooldown = 0f;
    [SerializeField] private Animator armMotion;
    [Tooltip("Handle position in weapon sprite units, measured from the imported pivot before flipping.")]
    [SerializeField] private Vector2 gripOffset;
    [SerializeField, Min(0.1f)] private float swingSpeed = 1f;
    private float currCooldown = 0f;
    private Animator animator;
    private Quaternion inverseRestRotation;
    private Quaternion restRotation;
    private Vector3 handPosition, scaledGrip;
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
        restRotation = transform.localRotation;
        var sprite = GetComponent<SpriteRenderer>();
        Vector2 grip = gripOffset;
        if (sprite != null && sprite.flipX) grip.x = -grip.x;
        if (sprite != null && sprite.flipY) grip.y = -grip.y;
        scaledGrip = Vector3.Scale(grip, transform.localScale);
        handPosition = transform.localPosition + restRotation * scaledGrip;
        strikeCollider = GetComponent<Collider2D>();
        strikeCollider.enabled = false;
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
        ApplyHandPose();
        strikeCollider.enabled = !hitThisSwing && striking;
    }

    void LateUpdate()
    {
        if (armMotion != null) ApplyHandPose();
    }

    private void ApplyHandPose()
    {
        Quaternion rotation = restRotation * armMotion.transform.localRotation * inverseRestRotation;
        transform.SetLocalPositionAndRotation(handPosition - rotation * scaledGrip, rotation);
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
