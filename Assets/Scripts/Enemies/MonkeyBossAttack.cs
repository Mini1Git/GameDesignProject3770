using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

// Monkey King boss attacks.
//
// Phase 1 (above half health): only melee mode.
// Phase change: stands still, slowly turns white and can't be hurt, then switches to the
//   phase 2 sprite (bigger fists).
// Phase 2: melee mode and dash mode take turns, and it charges up a bit faster.
//
// Melee mode: walks up to the player, hits twice, then pauses for a moment.
//   Each hit is a short ram if the player is right up against it (the bone misses that close),
//   otherwise a swing of the bone.
// Dash mode: dashes through the player 3 times, then stands still so the player can hit back.
//
// Every hit and dash starts with a charge-up where the body turns orange.
[DisallowMultipleComponent]
public class MonkeyBossAttack : MonoBehaviour
{
    [SerializeField] private MonkeyBossWeapon weapon;
    [SerializeField] private SpriteRenderer heldWeapon;
    [SerializeField] private Vector2 handPosition;
    [Header("Phases")]
    [Tooltip("Phase 2 starts when health drops to this much of max health (0.5 = half).")]
    [SerializeField, Range(0f, 1f)] private float phaseTwoHealth = 0.5f;
    [Tooltip("Charge-up time in phase 1. Phase 2 uses the windup set on the weapon.")]
    [SerializeField, Min(0.01f)] private float phaseOneWindup = 0.6f;
    [Tooltip("How long the phase change takes. The boss can't be hurt during it.")]
    [SerializeField, Min(0f)] private float phaseChangeTime = 2f;
    [Tooltip("Body sprite from phase 2 on. Leave empty to keep the phase 1 sprite.")]
    [SerializeField] private Sprite phaseTwoSprite;
    [Tooltip("Where the bone is held in phase 2, since the phase 2 fists are bigger and lower.")]
    [SerializeField] private Vector2 phaseTwoHandPosition = new Vector2(0.20f, -0.34f);
    [Header("Melee Mode")]
    [Tooltip("If the player is closer than this, the boss rams them instead of swinging the bone.")]
    [SerializeField, Min(0f)] private float ramRange = 0.15f;
    [Tooltip("How far the boss lunges forward when it rams.")]
    [SerializeField, Min(0f)] private float ramDistance = 0.3f;
    [Header("Dash Mode")]
    [Tooltip("If the player is closer than this, the boss starts its dashes.")]
    [SerializeField, Min(0f)] private float dashTriggerRange = 1.5f;
    [Tooltip("How far each dash goes. Keep it longer than the trigger range so the boss goes through the player.")]
    [SerializeField, Min(0f)] private float dashDistance = 2.2f;
    [Tooltip("How long the boss stands still after its dashes, so the player can hit back.")]
    [SerializeField, Min(0f)] private float restTime = 2f;

    // The steps of each combo.
    // Hit: ram or bone swing, decided when the hit starts. Recover / Rest: stand still.
    private enum Move { Hit, Dash, Recover, Rest }
    private static readonly Move[] MeleeCombo = { Move.Hit, Move.Hit, Move.Recover };
    private static readonly Move[] DashCombo = { Move.Dash, Move.Dash, Move.Dash, Move.Rest };

    private SpriteRenderer body;
    private NavMeshAgent agent;
    private enemyBase stats;
    private Color restColor;
    private Vector2 aim;
    private float elapsed, windup, dashLength, dashProgress;
    private float lean, boneAngle, leanFrom, boneFrom;
    private bool attacking, inMove, struck, ramming, swingBone, lastComboWasDash;
    private bool phaseTwoStarted, changingPhase;
    private float changeElapsed;
    private SpriteRenderer whiteOverlay;

    // true during the phase change; enemyBase ignores all damage while it is
    public bool IsInvincible => changingPhase;
    private Move[] combo;
    private int comboIndex;
    private Collider2D targetCollider;
    private player target;
    private readonly List<Collider2D> weaponContacts = new List<Collider2D>();

    private bool InPhaseTwo => stats != null && stats.maxHealth > 0
        && stats.health <= stats.maxHealth * phaseTwoHealth;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        agent = GetComponent<NavMeshAgent>();
        stats = GetComponent<enemyBase>();
        restColor = body.color;
        if (weapon == null || heldWeapon == null)
        {
            Debug.LogWarning("MonkeyBossAttack needs a weapon and a held weapon renderer.", this);
            enabled = false;
            return;
        }
        heldWeapon.sprite = weapon.sprite;
        PoseWeapon(-weapon.strike.arc * 0.5f);
    }

    // Called every physics step by enemyBase. Returns true while the boss is busy
    // (attacking or changing phase), so the normal chase code waits.
    public bool Tick(GameObject playerObject)
    {
        if (!enabled) return false;
        if (target == null || target.gameObject != playerObject)
        {
            target = playerObject.GetComponent<player>();
            targetCollider = playerObject.GetComponent<Collider2D>();
        }
        if (target == null || targetCollider == null) return false;
        if (!phaseTwoStarted && InPhaseTwo) StartPhaseChange();
        if (changingPhase)
        {
            TickPhaseChange();
            return true;
        }
        MonkeyStrike strike = weapon.strike;
        if (!attacking)
        {
            // phase 1: always melee. phase 2: switch between melee and dash after every combo
            bool dashMode = InPhaseTwo && !lastComboWasDash;
            if (DistanceToTarget() > (dashMode ? dashTriggerRange : strike.reach)) return false;
            combo = dashMode ? DashCombo : MeleeCombo;
            lastComboWasDash = dashMode;
            comboIndex = 0;
            attacking = true;
        }
        if (!inMove) BeginMove();

        elapsed += Time.fixedDeltaTime;
        switch (combo[comboIndex])
        {
            case Move.Recover: TickStill(strike.recovery, strike); break;
            case Move.Rest: TickStill(restTime, strike); break;
            default: TickAttack(strike); break;
        }
        return true;
    }

    private float DistanceToTarget()
    {
        Vector2 origin = transform.position;
        return (targetCollider.ClosestPoint(origin) - origin).magnitude;
    }

    // Stops the current attack and puts a white copy of the body on top of it.
    // The copy starts see-through and fades in, so the boss slowly turns white.
    private void StartPhaseChange()
    {
        phaseTwoStarted = true;
        if (attacking) EndCombo();
        changingPhase = true;
        changeElapsed = 0f;
        lastComboWasDash = false; // phase 2 starts with the dash mode
        Material flash = gameFeel.Instance != null ? gameFeel.Instance.whiteFlash : null;
        if (flash == null) return;
        whiteOverlay = new GameObject("Phase Change Flash").AddComponent<SpriteRenderer>();
        whiteOverlay.transform.SetParent(transform, false);
        whiteOverlay.sprite = body.sprite;
        whiteOverlay.flipX = body.flipX;
        whiteOverlay.flipY = body.flipY;
        whiteOverlay.sharedMaterial = flash;
        whiteOverlay.sortingLayerID = body.sortingLayerID;
        whiteOverlay.sortingOrder = body.sortingOrder + 1;
        whiteOverlay.color = new Color(1f, 1f, 1f, 0f);
    }

    // Fades the white copy in. Once fully white, switches to the phase 2 sprite,
    // moves the bone to the new fist and removes the white copy.
    private void TickPhaseChange()
    {
        changeElapsed += Time.fixedDeltaTime;
        float whiteness = phaseChangeTime > 0f ? Mathf.Clamp01(changeElapsed / phaseChangeTime) : 1f;
        if (whiteOverlay != null) whiteOverlay.color = new Color(1f, 1f, 1f, whiteness);
        if (whiteness < 1f) return;
        if (phaseTwoSprite != null) body.sprite = phaseTwoSprite;
        handPosition = phaseTwoHandPosition;
        if (whiteOverlay != null) Destroy(whiteOverlay.gameObject);
        whiteOverlay = null;
        changingPhase = false;
        PoseWeapon(-weapon.strike.arc * 0.5f);
    }

    // Sets up the next step. Each step aims at where the player is right now
    // and keeps that direction until it's done.
    private void BeginMove()
    {
        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)targetCollider.bounds.center - origin;
        aim = toPlayer.sqrMagnitude > 0.000001f ? toPlayer.normalized : -(Vector2)transform.up;
        Move move = combo[comboIndex];
        ramming = move == Move.Hit && DistanceToTarget() <= ramRange;
        swingBone = move == Move.Dash || (move == Move.Hit && !ramming);
        if (move == Move.Dash) dashLength = dashDistance;
        else dashLength = ramming ? ramDistance : 0f;
        windup = InPhaseTwo ? weapon.strike.windup : phaseOneWindup;
        leanFrom = lean;
        boneFrom = boneAngle;
        dashProgress = 0f;
        elapsed = 0f;
        struck = false;
        inMove = true;
    }

    // Charge up (turn orange, lean back), then do the ram, swing or dash.
    private void TickAttack(MonkeyStrike strike)
    {
        float halfArc = strike.arc * 0.5f;
        if (elapsed < windup)
        {
            float progress = elapsed / windup;
            body.color = Color.Lerp(restColor, new Color(1f, 0.60f, 0.34f), progress);
            SetBodyPose(Mathf.Lerp(leanFrom, -14f, progress));
            PoseWeapon(Mathf.Lerp(boneFrom, swingBone ? -halfArc - 22f : -halfArc, progress));
            return;
        }

        body.color = restColor;
        float actionTime = elapsed - windup;
        float progressThroughAction = Mathf.Clamp01(actionTime / strike.swing);
        Vector3 previousCentre = heldWeapon.bounds.center;
        float previousAngle = heldWeapon.transform.eulerAngles.z;
        if (dashLength > 0f) DashTo(progressThroughAction);
        SetBodyPose(Mathf.Lerp(-14f, 12f, progressThroughAction));
        if (swingBone) PoseWeapon(Mathf.Lerp(-halfArc - 22f, halfArc, progressThroughAction));
        // ram: body hurts. swing: bone hurts. dash: both hurt. Only one hit per step.
        bool hit = (dashLength > 0f && BodyHitsTarget(strike.reach))
            || (swingBone && WeaponCrossesTarget(previousCentre, previousAngle));
        if (!struck && actionTime <= strike.swing + Time.fixedDeltaTime && hit)
        {
            target.takeDmg(strike.damage, transform);
            struck = true;
        }
        if (actionTime >= strike.swing) NextMove();
    }

    // Stand still: ease back into the normal pose, then wait until the time is up.
    private void TickStill(float duration, MonkeyStrike strike)
    {
        float settle = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, strike.recovery));
        SetBodyPose(Mathf.Lerp(leanFrom, 0f, settle));
        PoseWeapon(Mathf.Lerp(boneFrom, -strike.arc * 0.5f, settle));
        if (elapsed >= Mathf.Max(duration, strike.recovery)) NextMove();
    }

    // Goes to the next step, or ends the combo after the last one.
    private void NextMove()
    {
        inMove = false;
        body.color = restColor;
        comboIndex++;
        if (comboIndex >= combo.Length) EndCombo();
    }

    // Back to normal: standing pose, normal colour, chasing again.
    private void EndCombo()
    {
        inMove = false;
        combo = null;
        SetBodyPose(0f);
        attacking = false;
        body.color = restColor;
        PoseWeapon(-weapon.strike.arc * 0.5f);
    }

    // Moves the boss forward for a ram or dash. Uses the NavMeshAgent so it can't go through walls.
    private void DashTo(float progress)
    {
        Vector3 step = aim * (dashLength * (progress - dashProgress));
        dashProgress = progress;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) agent.Move(step);
        else transform.position += step;
    }

    // Is the player within this distance of the boss's body?
    private bool BodyHitsTarget(float radius)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << targetCollider.gameObject.layer);
        Physics2D.OverlapCircle(transform.position, radius, filter, weaponContacts);
        return weaponContacts.Contains(targetCollider);
    }

    // Turns the body to face the attack direction, leaning by this many degrees.
    private void SetBodyPose(float angle)
    {
        lean = angle;
        transform.up = Quaternion.Euler(0f, 0f, angle) * -aim;
    }

    // Did the bone touch the player while moving from its last position to its current one?
    // Checks several in-between positions so a fast swing can't skip over the player.
    private bool WeaponCrossesTarget(Vector3 start, float startAngle)
    {
        Transform handle = heldWeapon.transform;
        Vector2 size = Vector3.Scale(heldWeapon.sprite.bounds.size, handle.lossyScale);
        Vector2 end = heldWeapon.bounds.center;
        float turn = Mathf.DeltaAngle(startAngle, handle.eulerAngles.z);
        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / 5f));
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(1 << targetCollider.gameObject.layer);
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            Physics2D.OverlapBox(Vector2.Lerp(start, end, t), size, startAngle + turn * t, filter, weaponContacts);
            if (weaponContacts.Contains(targetCollider)) return true;
        }
        return false;
    }

    // Puts the bone in the boss's hand, turned this many degrees from the facing direction.
    private void PoseWeapon(float angle)
    {
        if (weapon.sprite == null) return;
        boneAngle = angle;
        Vector2 forward = attacking ? aim : -(Vector2)transform.up;
        Vector2 axis = Quaternion.Euler(0f, 0f, angle) * forward;
        Transform handle = heldWeapon.transform;
        handle.up = axis;
        handle.position = transform.TransformPoint(handPosition) - handle.TransformVector(weapon.gripOffset);
    }

    // Called by enemyBase when the boss is staggered or knocked back.
    // Skips the current hit or dash and carries on with the rest of the combo.
    // Standing still (recover / rest) can't be skipped.
    public void Interrupt()
    {
        if (!attacking || !inMove) return;
        Move move = combo[comboIndex];
        if (move == Move.Recover || move == Move.Rest) return;
        NextMove();
    }
}
