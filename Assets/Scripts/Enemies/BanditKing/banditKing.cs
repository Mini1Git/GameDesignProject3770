using UnityEngine;
using UnityEngine.AI;

// Bandit King boss. Fights exactly like enemyMelee (navmesh chase + swing), and every
// meleeDuration seconds he stops, pulls out throwing knives and throws a set of volleys
// (by default 3 knives, 3 knives, then 5 knives) before going back to melee.

public class banditKing : enemyMelee
{
    [Header("Phase Timing")]
    [Tooltip("Seconds of melee (while chasing the player) before switching to knives")]
    public float meleeDuration = 30f;
    [Tooltip("Pause after drawing the knives before the first throw")]
    public float drawTime = 0.6f;
    [Tooltip("Seconds between each throw")]
    public float timeBetweenThrows = 1f;
    [Tooltip("Pause after the last throw before going back to melee")]
    public float recoverTime = 0.6f;

    [Header("Knife Throws")]
    public GameObject knifePrefab;
    [Tooltip("How many knives each throw has, in order. 3, 3, 5 = two 3-way throws then a 5-way throw")]
    public int[] knivesPerThrow = { 3, 3, 5 };
    [Tooltip("Degrees between neighbouring knives in a throw")]
    public float spreadAngle = 15f;
    [Tooltip("How far in front of him the knives spawn")]
    public float throwDistance = 0.25f;
    [Tooltip("Knives are destroyed after this many seconds if they hit nothing")]
    public float knifeLifetime = 5f;

    [Header("Visuals")]
    [Tooltip("Shown only while he is in knife mode (e.g. knives in his hand)")]
    public GameObject heldKnives;

    [Header("Melee Weapon")]
    [Tooltip("Pivot at his hand holding the sword. It turns during the melee swing and is hidden in knife mode")]
    public Transform weaponPivot;
    [Tooltip("Sword angle in degrees over one swing (0 = swing starts, 1 = swing ends). 0 = pointing forward, negative = out to the left, positive = across to the right")]
    public AnimationCurve swingAngle = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.25f, -55f),  // wind up out to the left
        new Keyframe(0.35f, -55f),  // short hold
        new Keyframe(0.62f, 50f),   // sweep left -> right across the front (the hit lands during this)
        new Keyframe(0.8f, 30f),    // then ease back...
        new Keyframe(1f, 0f));      // ...to pointing forward again

    public bool InRangedMode => ranged;

    private bool ranged;
    private float phaseTimer;
    private int throwIndex;
    private NavMeshAgent bossAgent;
    private attackEnemy meleeAttack;
    private attackAreaEnemy meleeArea;
    private Collider2D[] ownColliders;
    private Quaternion weaponRest;
    private SpriteRenderer[] weaponSprites;
    private Animator swingAnimator;

    protected override void Awake()
    {
        base.Awake();
        bossAgent = GetComponent<NavMeshAgent>();
        meleeAttack = GetComponentInChildren<attackEnemy>();
        meleeArea = GetComponentInChildren<attackAreaEnemy>();
        ownColliders = GetComponentsInChildren<Collider2D>(true);
        phaseTimer = meleeDuration;
        if (heldKnives != null) heldKnives.SetActive(false);
        if (weaponPivot != null)
        {
            weaponRest = weaponPivot.localRotation;
            weaponSprites = weaponPivot.GetComponentsInChildren<SpriteRenderer>(true);
        }
        if (meleeAttack != null) swingAnimator = meleeAttack.GetComponentInChildren<Animator>();
    }

    // turns the sword along the swingAngle curve, timed to the melee attack's Swing animation
    void LateUpdate()
    {
        if (weaponPivot == null) return;
        float angle = 0f;
        if (swingAnimator != null && swingAnimator.isActiveAndEnabled)
        {
            AnimatorStateInfo state = swingAnimator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Swing")) angle = swingAngle.Evaluate(Mathf.Clamp01(state.normalizedTime));
        }
        weaponPivot.localRotation = weaponRest * Quaternion.Euler(0, 0, angle);
    }

    void showWeapon(bool show)
    {
        if (weaponSprites == null) return;
        foreach (SpriteRenderer r in weaponSprites)
            if (r != null) r.enabled = show;
    }

    protected override void FixedUpdate()
    {
        if (!ranged)
        {
            base.FixedUpdate(); // normal melee chase
            // the 30s clock only runs while he is actually fighting the player
            if (aggroed && player != null)
            {
                phaseTimer -= Time.fixedDeltaTime;
                if (phaseTimer <= 0f) enterRanged();
            }
            return;
        }

        if (player == null)
        {
            enterMelee();
            return;
        }

        holdStill();
        facePlayer();

        if (IsKnockedBack) return; // a hit/stagger delays the next throw
        phaseTimer -= Time.fixedDeltaTime;
        if (phaseTimer > 0f) return;

        if (throwIndex < knivesPerThrow.Length)
        {
            throwKnives(knivesPerThrow[throwIndex]);
            throwIndex++;
            phaseTimer = throwIndex < knivesPerThrow.Length ? timeBetweenThrows : recoverTime;
        }
        else
        {
            enterMelee();
        }
    }

    void enterRanged()
    {
        ranged = true;
        throwIndex = 0;
        phaseTimer = drawTime;
        if (meleeAttack != null) meleeAttack.cancelAttack();
        if (meleeArea != null) meleeArea.enabled = false; // stops the swing from triggering
        if (heldKnives != null) heldKnives.SetActive(true);
        showWeapon(false); // puts the sword away while throwing
        holdStill();
    }

    void enterMelee()
    {
        ranged = false;
        phaseTimer = meleeDuration;
        if (meleeArea != null) meleeArea.enabled = true;
        if (heldKnives != null) heldKnives.SetActive(false);
        showWeapon(true);
        if (bossAgent != null && bossAgent.isActiveAndEnabled && bossAgent.isOnNavMesh) bossAgent.isStopped = false;
    }

    void holdStill()
    {
        if (bossAgent == null || !bossAgent.isActiveAndEnabled || !bossAgent.isOnNavMesh) return;
        bossAgent.isStopped = true;
        bossAgent.ResetPath();
    }

    void facePlayer()
    {
        Vector2 toPlayer = player.transform.position - transform.position;
        if (toPlayer.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg + facingAngleOffset;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.Euler(0, 0, angle), 180f * Time.fixedDeltaTime * turnSpeed);
    }

    // throws `count` knives in a fan centred on the player
    void throwKnives(int count)
    {
        if (knifePrefab == null || count <= 0) return;

        Vector2 toPlayer = player.transform.position - transform.position;
        float aim = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        float first = aim - spreadAngle * (count - 1) / 2f;

        Collider2D[] volley = new Collider2D[count];
        for (int i = 0; i < count; i++)
        {
            float angle = first + spreadAngle * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            Vector3 spawnPos = transform.position + (Vector3)(dir * throwDistance);

            // projectile.cs flies along its right (x) axis, same as the ranger's rocks
            GameObject knife = Instantiate(knifePrefab, spawnPos, Quaternion.Euler(0, 0, angle));
            if (knifeLifetime > 0f) Destroy(knife, knifeLifetime);

            // knives start overlapping him and each other, so stop them destroying each other on spawn
            Collider2D knifeCol = knife.GetComponent<Collider2D>();
            volley[i] = knifeCol;
            if (knifeCol == null) continue;
            foreach (Collider2D own in ownColliders)
                if (own != null) Physics2D.IgnoreCollision(knifeCol, own);
            for (int j = 0; j < i; j++)
                if (volley[j] != null) Physics2D.IgnoreCollision(knifeCol, volley[j]);
        }
    }
}
