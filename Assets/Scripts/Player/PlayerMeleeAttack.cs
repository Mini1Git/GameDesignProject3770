using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(player), typeof(inventory))]
public class PlayerMeleeAttack : MonoBehaviour
{
    [SerializeField] private Animator weaponAnimator;
    [SerializeField] private Vector2 palmPosition = new Vector2(-0.20f, -0.175f);
    [Tooltip("How far (world units) clip motion may carry the weapon from the palm outside a strike.")]
    [SerializeField, Min(0.001f)] private float handRange = 0.05f;
    [Tooltip("Clip time (0-1) over which full clip motion eases in before and out after each hit window.")]
    [SerializeField, Range(0f, 0.2f)] private float strikeEase = 0.06f;
    private Transform heldWeapon;
    private Vector3 restMotionPosition;
    private float heldStrike;
    private float blendFromStrike;
    [Header("Charge Full Cue")]
    [SerializeField, Min(1f)] private float chargeFullPulseScale = 1.2f;
    [SerializeField, Min(0.01f)] private float chargeFullPulseDuration = 0.15f;
    [Header("Hit Detection")]
    [SerializeField] private LayerMask enemyLayers = ~0;
    [Header("Damage Ratio Knockback")]
    [SerializeField, Min(0f)] private float knockbackMultiplier = 0.2f;
    [SerializeField, Min(0f)] private float maxKnockbackDistance = 0.15f;
    public float minHeavyKnockbackDistance = 0.12f;
    [Header("Click Combo")]
    public float comboStart = 0.6f;
    public float comboBlendTime = 0.06f;

    private const string ChargeFullSoundPath = "Audio/SE/chargeFull";
    private static readonly int SwingState = Animator.StringToHash("Base Layer.Swing");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
    private static readonly int SwingTrigger = Animator.StringToHash("Swing");
    private readonly HashSet<enemyBase> hitEnemies = new HashSet<enemyBase>();
    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private player owner;
    private inventory items;
    private RuntimeAnimatorController defaultController;
    private AnimationClip defaultSwingClip;
    private AnimationClip attackClip;
    private AnimatorOverrideController swingOverride;
    private GameObject hitPoseSampler;
    private Stamina_System attackStamina;
    private weaponData attackWeapon;
    private AudioClip chargeFullSound;
    private AudioSource sfx;
    private TrailRenderer swingTrail;
    private SpriteRenderer weaponRenderer;
    private bool trailOn;
    private AnimatorOverrideController comboOverride;
    private bool comboQueued;
    private bool comboBackswing;
    private float blendTimer;
    private Vector3 blendFromPosition;
    private Quaternion blendFromRotation;
    private bool charging;
    private bool chargeStarted;
    private bool chargeFull;
    private bool pulsing;
    private bool swinging;
    private bool normalAttack;
    public bool UsingStamina => chargeStarted || swinging;
    public bool LastAttackWasHeavy => !normalAttack; // true when the last swing was a charged heavy attack
    private int strikeDamage;
    private int attackDamage;
    private int lastHitWindow;
    private float heldTime;
    private float raiseStartedAt;
    private float chargeProgress;
    private float pulseElapsed;
    private float lastProgress;
    private Vector3 weaponScale;
    private Vector2 attackOffset;
    private Vector2 attackSize;

    private bool CanAct => isActiveAndEnabled && Time.timeScale > 0f && owner != null
        && owner.isActiveAndEnabled && owner.canAct && weaponAnimator != null
        && weaponAnimator.isActiveAndEnabled;

    private bool HasSameWeapon => attackWeapon != null && items != null
        && items.getActiveQuickItem() == attackWeapon;

    private float AdditionalChargeCost => Mathf.Max(0, attackWeapon.staminaCost - attackWeapon.lightStaminaCost);

    private void Awake()
    {
        owner = GetComponent<player>();
        items = GetComponent<inventory>();
        heldWeapon = owner.mainHand != null ? owner.mainHand.transform : null;
        if (weaponAnimator == null && owner.mainHand != null)
            weaponAnimator = owner.mainHand.GetComponent<Animator>();
        if (weaponAnimator != null)
        {
            defaultController = weaponAnimator.runtimeAnimatorController;
            // The shared controller has one animated state (Swing); Idle has no clip.
            if (defaultController != null && defaultController.animationClips.Length > 0)
                defaultSwingClip = defaultController.animationClips[0];
            weaponScale = weaponAnimator.transform.localScale;
            weaponRenderer = weaponAnimator.GetComponent<SpriteRenderer>();
            restMotionPosition = weaponAnimator.transform.localPosition;
        }

        chargeFullSound = Resources.Load<AudioClip>(ChargeFullSoundPath);
        if (chargeFullSound == null)
        {
            Debug.LogWarning("Missing charge full sound at Resources/" + ChargeFullSoundPath);
        }
        sfx = GetComponent<AudioSource>();
        if (sfx == null)
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
        }
    }

    private void Start()
    {
        swingTrail = Instantiate(gameFeel.Instance.swingTrail, heldWeapon);
    }

    private void OnEnable()
    {
        items.onChanged += OnInventoryChanged;
    }

    public void BeginCharge()
    {
        // clicking during a light swing queues the next combo swing
        if (swinging && normalAttack)
        {
            comboQueued = true;
            return;
        }
        if (!CanAct || charging || swinging || defaultController == null || defaultSwingClip == null) return;
        attackWeapon = items.getActiveQuickItem() as weaponData;
        if (attackWeapon == null || attackWeapon.type != itemType.weapon) return;
        UseWeaponController();
        if (!weaponAnimator.HasState(0, SwingState)) return;
        heldTime = 0f;
        chargeProgress = 0f;
        charging = true;
    }

    public void ReleaseCharge()
    {
        if (!charging) return;
        charging = false;
        bool charged = chargeStarted;
        // held past the threshold without enough stamina to charge, the release does nothing
        if (!CanAct || !HasSameWeapon
            || (!charged && heldTime >= attackWeapon.chargedAttackThreshold))
        {
            CancelAttack();
            return;
        }
        attackStamina = Stamina_System.Instance;
        if (attackStamina == null || !attackStamina.isActiveAndEnabled)
        {
            CancelAttack();
            return;
        }

        normalAttack = !charged;
        // stamina was drained while charging, so the charge progress sets the damage
        float damage = attackWeapon.GetLightDamage(LevelingSystem.Instance);
        if (!normalAttack)
            damage *= Mathf.Max(1f, attackWeapon.chargedDamageMultiplier)
                * Mathf.Lerp(1f, Mathf.Max(1f, attackWeapon.fullChargeDamageMultiplier), chargeProgress);
        attackDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
        attackOffset = attackWeapon.meleeHitboxOffset;
        attackSize = attackWeapon.meleeHitboxSize;
        attackSize = new Vector2(Mathf.Max(0.01f, attackSize.x), Mathf.Max(0.01f, attackSize.y));

        // trail goes on the tip of the weapon, or the head for hammers
        // a bit further from the camera so it draws under the weapon
        Vector2 tip = attackOffset;
        if (attackWeapon.attackShape != AttackShape.Circle) tip.y += attackSize.y * 0.5f;
        swingTrail.transform.localPosition = new Vector3(tip.x, tip.y, 0.05f);
        Color trailColor = attackWeapon.trailColor;
        swingTrail.startColor = trailColor;
        swingTrail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
        swingTrail.widthMultiplier = attackWeapon.trailWidth;
        swingTrail.Clear();
        FlipWeapon(false);

        ClearChargePose();
        weaponAnimator.speed = Mathf.Max(0.1f, attackWeapon.attackSpeed);
        swinging = true;
        comboQueued = false;
        comboBackswing = false;
        lastProgress = 0f;
        lastHitWindow = -1;
        hitEnemies.Clear();
        if (normalAttack)
        {
            weaponAnimator.SetTrigger(SwingTrigger);
        }
        weaponAnimator.Update(0f);
        AnimatorStateInfo state = weaponAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != SwingState)
        {
            CancelAttack();
            return;
        }
        if (normalAttack && !attackStamina.TrySpend(attackWeapon.lightStaminaCost))
        {
            CancelAttack();
            return;
        }
        // a charged swing carries on from the raised pose 
        if (!normalAttack) lastProgress = state.normalizedTime;
        PlaySwingSound();
    }

    private void PlaySwingSound()
    {
        string sound;
        switch (attackWeapon.attackShape)
        {
            case AttackShape.Arc: sound = "Sword"; break;
            case AttackShape.Circle: sound = "Hammer"; break;
            case AttackShape.Thrust: sound = "Thrust"; break;
            default: return;
        }

        string prefix = normalAttack ? "Audio/SE/LightAttack" : "Audio/SE/HeavyAttack";
        AudioClip clip = Resources.Load<AudioClip>(prefix + sound);
        if (clip != null) sfx.PlayOneShot(clip);
    }

    private void UseWeaponController(bool charged = false)
    {
        attackClip = attackWeapon.meleeSwingAnimation != null ? attackWeapon.meleeSwingAnimation : defaultSwingClip;
        if (charged && attackWeapon.chargedSwingAnimation != null)
            attackClip = attackWeapon.chargedSwingAnimation;
        if (attackClip != defaultSwingClip)
        {
            if (swingOverride == null) swingOverride = new AnimatorOverrideController(defaultController);
            swingOverride[defaultSwingClip] = attackClip;
            weaponAnimator.runtimeAnimatorController = swingOverride;
        }
        else weaponAnimator.runtimeAnimatorController = defaultController;
    }

    // the backswing has its own controller, changing the clip on the one that's playing would restart it
    private void UseComboController()
    {
        if (comboOverride == null) comboOverride = new AnimatorOverrideController(defaultController);
        comboOverride[defaultSwingClip] = attackWeapon.comboSwingAnimation;
        attackClip = attackWeapon.comboSwingAnimation;
        weaponAnimator.runtimeAnimatorController = comboOverride;
    }

    private bool StartComboSwing()
    {
        if (!attackStamina.TrySpend(attackWeapon.lightStaminaCost)) return false;

        Transform hand = weaponAnimator.transform;
        blendFromPosition = hand.localPosition;
        blendFromRotation = heldWeapon.localRotation;
        blendFromStrike = heldStrike;

        // weapons with a combo swing alternate directions and skip the wind up,
        // since the last swing already ended on that side
        float start = 0f;
        if (attackWeapon.comboSwingAnimation != null)
        {
            comboBackswing = !comboBackswing;
            start = attackWeapon.hitStart;
            if (comboBackswing) UseComboController();
            else UseWeaponController();
        }
        FlipWeapon(comboBackswing && attackWeapon.flipOnBackswing);
        weaponAnimator.speed = Mathf.Max(0.1f, attackWeapon.attackSpeed);
        weaponAnimator.Play(SwingState, 0, start);
        weaponAnimator.Update(0f);
        if (weaponAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != SwingState)
        {
            CancelAttack();
            return true;
        }

        blendTimer = comboBlendTime;
        lastProgress = start;
        lastHitWindow = -1;
        hitEnemies.Clear();
        PlaySwingSound();
        return true;
    }

    // Clips animate the motion driver. The sprite's grip sits on the painted palm, moved by
    // the clip's offset from rest: kept within handRange, except during a strike (strike = 1)
    // where the full clip motion plays like the old hand did. Hit queries use this same pose.
    private void GetHeldPose(Transform motion, weaponData weapon, float strike, out Vector3 position, out Quaternion rotation)
    {
        Quaternion local = motion.localRotation;
        Vector3 offset = motion.localPosition;
        if (blendTimer > 0f && comboBlendTime > 0f)
        {
            float t = 1f - Mathf.Clamp01(blendTimer / comboBlendTime);
            local = Quaternion.Slerp(blendFromRotation, local, t);
            offset = Vector3.Lerp(blendFromPosition, offset, t);
            strike = Mathf.Lerp(blendFromStrike, strike, t);
        }
        rotation = motion.parent.rotation * local;
        offset = motion.parent.TransformVector(offset - restMotionPosition);
        // soft limit: small moves pass through, large ones flatten out near handRange
        float distance = offset.magnitude;
        if (distance > 0.0001f)
        {
            float held = handRange * (float)System.Math.Tanh(distance / handRange);
            offset *= Mathf.Lerp(held, distance, Mathf.Clamp01(strike)) / distance;
        }
        position = transform.TransformPoint(palmPosition) + offset
            - rotation * Vector3.Scale(weapon.gripOffset, motion.lossyScale);
    }

    // 1 inside the current attack's hit windows, easing to 0 over strikeEase around them
    private float StrikeWeight(float progress)
    {
        if (!swinging || attackWeapon == null) return 0f;
        ChargedHitWindow[] windows = attackWeapon.chargedHitWindows;
        if (!normalAttack && windows != null && windows.Length > 0)
        {
            float weight = 0f;
            foreach (ChargedHitWindow window in windows)
                weight = Mathf.Max(weight, WindowWeight(progress, window.startPercent / 100f, window.endPercent / 100f));
            return weight;
        }
        return normalAttack ? WindowWeight(progress, attackWeapon.hitStart, attackWeapon.hitEnd)
            : WindowWeight(progress, attackWeapon.chargedHitStart, attackWeapon.chargedHitEnd);
    }

    private float WindowWeight(float progress, float start, float end)
    {
        if (progress >= start && progress <= end) return 1f;
        if (strikeEase <= 0f) return 0f;
        float gap = progress < start ? start - progress : progress - end;
        return Mathf.SmoothStep(1f, 0f, gap / strikeEase);
    }

    private void Update()
    {
        if ((charging || swinging) && (!CanAct || !HasSameWeapon)) CancelAttack();
        if (charging) UpdateCharge(Time.deltaTime);
        if (pulsing) UpdatePulse();
    }

    private void UpdateCharge(float deltaTime)
    {
        float previousHeldTime = heldTime;
        heldTime += deltaTime;
        if (heldTime < attackWeapon.chargedAttackThreshold) return;
        Stamina_System stamina = Stamina_System.Instance;
        if (stamina == null || !stamina.isActiveAndEnabled) return;
        if (!chargeStarted)
        {
            if (!stamina.TrySpend(attackWeapon.lightStaminaCost))
            {
                CancelAttack();
                return;
            }
            UseWeaponController(true);
            chargeStarted = true;
            raiseStartedAt = heldTime;
            // freeze the swing clip so the sword stays in its raised pose
            weaponAnimator.speed = 0f;
        }
        float raise = Mathf.Clamp01((heldTime - raiseStartedAt)
            / Mathf.Max(0.01f, attackWeapon.chargeRaiseDuration));
        weaponAnimator.Play(SwingState, 0, raise * attackWeapon.chargePoseTime);

        if (chargeFull) return;
        // Only the part of this frame after the threshold contributes to charge.
        float chargeDelta = heldTime - Mathf.Max(previousHeldTime, attackWeapon.chargedAttackThreshold);
        float gain = Mathf.Min(chargeDelta / Mathf.Max(0.01f,
            attackWeapon.fullChargeDuration - attackWeapon.chargedAttackThreshold), 1f - chargeProgress);
        float cost = AdditionalChargeCost;
        float paid = stamina.ConsumeStamina(gain * cost);
        chargeProgress += cost > 0f ? paid / cost : gain;

        if (Mathf.Approximately(chargeProgress, 1f))
        {
            chargeProgress = 1f;
            chargeFull = true;
            pulsing = true;
            pulseElapsed = 0f;
            if (chargeFullSound != null) sfx.PlayOneShot(chargeFullSound);
        }
        // if out of stamina, automatically swing with the charge built so far
        else if (cost > 0f && stamina.Stamina <= 0f)
        {
            weaponAnimator.Update(0f);
            ReleaseCharge();
        }
    }

    private void UpdatePulse()
    {
        if (weaponAnimator == null)
        {
            pulsing = false;
            return;
        }
        pulseElapsed += Time.deltaTime;
        float t = pulseElapsed / chargeFullPulseDuration;
        if (t >= 1f)
        {
            pulsing = false;
            weaponAnimator.transform.localScale = weaponScale;
            return;
        }
        // scale the sword up and down to cue the player that the charge is full
        weaponAnimator.transform.localScale = weaponScale
            * Mathf.Lerp(1f, chargeFullPulseScale, Mathf.Sin(t * Mathf.PI));
    }

    private void LateUpdate()
    {
        if (blendTimer > 0f) blendTimer = Mathf.Max(0f, blendTimer - Time.deltaTime);
        UpdateHeldWeapon();
        if (!swinging) return;
        if (!CanAct || !HasSameWeapon || attackStamina == null || !attackStamina.isActiveAndEnabled)
        {
            CancelAttack();
            return;
        }
        AnimatorStateInfo state = weaponAnimator.GetCurrentAnimatorStateInfo(0);
        // A very slow frame can advance all the way to Idle. Still resolve the crossed window.
        float progress = state.fullPathHash == SwingState ? state.normalizedTime : 1f;
        trailOn = false;
        ChargedHitWindow[] windows = attackWeapon.chargedHitWindows;
        if (!normalAttack && windows != null && windows.Length > 0)
        {
            for (int i = 0; i < windows.Length; i++)
                ProcessHitWindow(i, progress, windows[i].startPercent / 100f, windows[i].endPercent / 100f);
        }
        else
            ProcessHitWindow(0, progress,
                normalAttack ? attackWeapon.hitStart : attackWeapon.chargedHitStart,
                normalAttack ? attackWeapon.hitEnd : attackWeapon.chargedHitEnd);
        swingTrail.emitting = trailOn;
        lastProgress = progress;

        if (comboQueued && normalAttack && progress >= Mathf.Max(comboStart, attackWeapon.hitEnd))
        {
            comboQueued = false;
            if (StartComboSwing()) return;
        }
        if (state.fullPathHash != SwingState)
        {
            weaponAnimator.speed = 1f;
            swinging = false;
            if (weaponRenderer != null) weaponRenderer.flipX = false;
            return;
        }
    }

    // mirrors the weapon around the hand so a curved blade faces the way it swings
    private void FlipWeapon(bool flip)
    {
        if (weaponRenderer != null) weaponRenderer.flipX = flip;
        attackOffset.x = flip ? -attackWeapon.meleeHitboxOffset.x : attackWeapon.meleeHitboxOffset.x;
        Vector3 trailPosition = swingTrail.transform.localPosition;
        trailPosition.x = attackOffset.x;
        swingTrail.transform.localPosition = trailPosition;
    }
    
    private void UpdateHeldWeapon()
    {
        if (heldWeapon == null || weaponAnimator == null || heldWeapon == weaponAnimator.transform) return;
        if (!(items.getActiveQuickItem() is weaponData weapon)) return;
        Transform motion = weaponAnimator.transform;
        float progress = 0f;
        if (swinging)
        {
            AnimatorStateInfo state = weaponAnimator.GetCurrentAnimatorStateInfo(0);
            progress = state.fullPathHash == SwingState ? state.normalizedTime : 1f;
        }
        heldStrike = StrikeWeight(progress);
        GetHeldPose(motion, weapon, heldStrike, out Vector3 position, out Quaternion rotation);
        heldWeapon.SetPositionAndRotation(position, rotation);
        heldWeapon.localScale = motion.localScale;
    }

    private void ProcessHitWindow(int index, float progress, float start, float end)
    {
        end = Mathf.Max(start, end);
        // the trail starts when the weapon starts moving forward, not when it can hit
        if (progress >= Mathf.Min(start, attackWeapon.chargePoseTime) && progress <= end) trailOn = true;
        if (index < lastHitWindow || progress < start || lastProgress > end) return;
        if (index != lastHitWindow)
        {
            // Multi-strike attacks may hit the same target again, once per distinct strike.
            hitEnemies.Clear();
            lastHitWindow = index;
            int count = normalAttack ? 1 : Mathf.Max(1, attackWeapon.chargedHitWindows?.Length ?? 0);
            strikeDamage = attackDamage / count + (index < attackDamage % count ? 1 : 0);
        }
        if (strikeDamage == 0) return;
        SampleHitWindow(progress, start, end);
    }

    private void SampleHitWindow(float progress, float start, float end)
    {
        if (hitPoseSampler == null)
        {
            // Transform-only probe: sample the real animation without moving the visible weapon.
            // builds can only sample the swing onto an active object with an Animator
            hitPoseSampler = new GameObject("Weapon Hit Pose", typeof(Animator)) { hideFlags = HideFlags.HideAndDontSave };
        }
        Transform pose = hitPoseSampler.transform;
        pose.SetParent(weaponAnimator.transform.parent, false);
        pose.localScale = weaponScale;
        float from = Mathf.Max(lastProgress, start);
        float to = Mathf.Min(progress, end);
        int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) / 0.02f));
        for (int i = 0; i <= steps; i++)
        {
            float time = Mathf.Lerp(from, to, (float)i / steps) * attackClip.length;
            attackClip.SampleAnimation(hitPoseSampler, time);
            if (heldWeapon == weaponAnimator.transform)
                QueryHits(pose.position, pose.eulerAngles.z, pose.lossyScale);
            else
            {
                // samples only fall inside the hit window, where the full motion plays
                GetHeldPose(pose, attackWeapon, 1f, out Vector3 position, out Quaternion rotation);
                QueryHits(position, rotation.eulerAngles.z, pose.lossyScale);
            }
        }
    }

    private void QueryHits(Vector3 position, float angle, Vector3 scale)
    {
        Matrix4x4 pose = Matrix4x4.TRS(position, Quaternion.Euler(0f, 0f, angle), scale);
        Vector2 centre = pose.MultiplyPoint3x4(attackOffset);
        Vector2 size = new Vector2(Mathf.Abs(attackSize.x * scale.x), Mathf.Abs(attackSize.y * scale.y));
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(enemyLayers);
        overlaps.Clear();
        if (attackWeapon.attackShape == AttackShape.Circle)
            Physics2D.OverlapCircle(centre, Mathf.Max(0.01f, attackWeapon.areaRadius)
                * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)), filter, overlaps);
        else
            Physics2D.OverlapBox(centre, size, angle, filter, overlaps);
        foreach (Collider2D collider in overlaps)
        {
            if (collider.transform.IsChildOf(transform)) continue;
            enemyBase enemy = collider.GetComponentInParent<enemyBase>();
            if (enemy == null || hitEnemies.Contains(enemy) || !enemy.takeDmg(strikeDamage)) continue;
            hitEnemies.Add(enemy);
            Vector2 direction = enemy.transform.position - transform.position;
            if (direction == Vector2.zero) direction = owner.AimDirection;
            gameFeel.Instance.meleeHit(collider.ClosestPoint(centre), direction, !normalAttack);
            gameFeel.Instance.spawn(attackWeapon.hitEffect, collider.ClosestPoint(centre), direction);
            // only heavy hits knock back so light combo hits don't push the enemy out of reach
            if (normalAttack || enemy.health <= 0 || enemy.maxHealth <= 0 || !enemy.TryGetComponent(out EnemyKnockback knockback)) continue;

            float distance = DamageRatioKnockback.CalculateDistance(strikeDamage, enemy.maxHealth, knockbackMultiplier, maxKnockbackDistance);
            distance = Mathf.Max(distance, minHeavyKnockbackDistance);
            knockback.Apply(direction, distance);
        }
    }

    private void OnInventoryChanged()
    {
        if ((charging || swinging) && !HasSameWeapon) CancelAttack();
    }

    public void CancelAttack()
    {
        charging = false;
        if ((swinging || chargeStarted) && weaponAnimator != null && weaponAnimator.isActiveAndEnabled)
        {
            weaponAnimator.ResetTrigger(SwingTrigger);
            weaponAnimator.Play(IdleState, 0, 0f);
            weaponAnimator.Update(0f);
        }
        ClearChargePose();
        swinging = false;
        hitEnemies.Clear();
        comboQueued = false;
        blendTimer = 0f;
        if (swingTrail != null) swingTrail.emitting = false;
        if (weaponRenderer != null) weaponRenderer.flipX = false;
    }

    private void ClearChargePose()
    {
        if (weaponAnimator != null)
        {
            weaponAnimator.speed = 1f;
            if (pulsing) weaponAnimator.transform.localScale = weaponScale;
        }
        chargeStarted = false;
        chargeFull = false;
        pulsing = false;
    }

    private void OnDisable()
    {
        items.onChanged -= OnInventoryChanged;
        CancelAttack();
    }

    private void OnDestroy()
    {
        if (hitPoseSampler != null) Destroy(hitPoseSampler);
        if (swingOverride != null)
        {
            if (weaponAnimator != null) weaponAnimator.runtimeAnimatorController = defaultController;
            Destroy(swingOverride);
        }
        if (comboOverride != null) Destroy(comboOverride);
    }

    private void OnDrawGizmosSelected()
    {
        if (weaponAnimator == null) return;
        var equipped = GetComponent<inventory>().getActiveQuickItem() as weaponData;
        if (equipped == null) return;
        Transform display = GetComponent<player>().mainHand.transform;
        Gizmos.color = Color.yellow;
        Matrix4x4 previous = Gizmos.matrix;
        if (equipped.attackShape == AttackShape.Circle)
        {
            Vector3 scale = display.lossyScale;
            Gizmos.matrix = Matrix4x4.TRS(display.TransformPoint(equipped.meleeHitboxOffset),
                Quaternion.identity, Vector3.one);
            Gizmos.DrawWireSphere(Vector3.zero, equipped.areaRadius
                * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
        }
        else
        {
            Gizmos.matrix = display.localToWorldMatrix;
            Gizmos.DrawWireCube(equipped.meleeHitboxOffset, equipped.meleeHitboxSize);
        }
        Gizmos.matrix = previous;
    }
}
