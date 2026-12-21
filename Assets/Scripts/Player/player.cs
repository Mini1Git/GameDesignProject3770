using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

public class player : MonoBehaviour
{
    // ───────────────────────── References ─────────────────────────
    public SpellCasting caster;
    public spell_SO activeSpell; // scriptable object with all the data of the currently active spell
    public GameObject mainHand;
    public GameObject offHand;
    const float OffHandIconSize = 0.10f;
    Vector3 offHandAnchor;

    public void SetActiveSpell(spell_SO spell)
    {
        activeSpell = spell;
        if (offHand == null || !offHand.TryGetComponent(out SpriteRenderer hand)) return;

        Sprite icon = spell != null ? spell.icon : null;
        hand.sprite = icon;
        hand.enabled = icon != null;
        if (icon == null) return;

        // Keep the chosen grip pixel on the palm regardless of the sprite pivot or resolution.
        Vector2 size = icon.rect.size;
        float unitsPerPixel = OffHandIconSize / Mathf.Max(size.x, size.y);
        Vector2 grip = Vector2.Scale(spell.gripPoint, size) - icon.pivot;
        hand.transform.localScale = Vector3.one * (unitsPerPixel * icon.pixelsPerUnit);
        hand.transform.localPosition = offHandAnchor - hand.transform.localRotation * (Vector3)(grip * unitsPerPixel);
    }

    [Header("Appearance")]
    [SerializeField] private float facingAngleOffset;
    [Tooltip("Weapons and spell aiming keep their original orientation and world size under the scaled character.")]
    [SerializeField] private Transform combatRoot;

    public Quaternion AimRotation => transform.rotation * Quaternion.Euler(0f, 0f, -facingAngleOffset);
    public Vector2 AimDirection => AimRotation * Vector3.right;
    Transform CombatTransform => combatRoot != null ? combatRoot : transform;

    Rigidbody2D rb;
    PlayerMeleeAttack meleeAttack;
    spellAim aim;
    bool aimingSpell;

    // ───────────────────────── Base stats ─────────────────────────
    // What a brand-new character has (all stats at 1), so keep these LOW.
    [Header("Base")]
    public float baseHealth = 3f;
    public float baseMana = 1f;
    public float baseStamina = 5f;
    public float baseSpeed = 1f;    // walking speed at Agility 1; the code never changes it

    // ───────────────────────── Scaling ─────────────────────────
    // How much each stat point adds on top of the base values.
    [Header("Stat Scaling")]
    public float multHealth = 15f;         // controls overall scale of gains
    public float healthGrowthRate = 0.5f;  // higher = faster early-game jump, earlier soft cap
    public float multMana = 15f;
    public float manaGrowthRate = 0.5f;
    public float multStamina = 15f;
    public float staminaGrowthRate = 0.5f;
    public float speedGrowth = 0.15f;
    public float speedMultiplier = 0.72f;
    public float maxSpeedBonus = 5f;       // cap on the speed Agility can add to baseSpeed

    // ───────────────────────── Current values ─────────────────────────
    [Header("Current Values")]
    public float health = 10;
    public float stamina = 10;
    public float mana = 10;

    // The max values are calculated from your stats in updatePlayerStats(), so other scripts
    // can read them but only this script can change them (and they don't show in the Inspector).
    public float maxHealth { get; private set; } = 10;
    public float maxStamina { get; private set; } = 10;
    public float maxMana { get; private set; } = 10;

    // ───────────────────────── Sprint ─────────────────────────
    [Header("Sprint")]
    public float sprintMultiplier = 1.5f;
    public float sprintStaminaCost;
    public bool isSprinting;
    public float speedIncrement = 0.1f; // currently unused
    float walkSpeed; // baseSpeed + Agility bonus, set in updatePlayerStats()

    // ───────────────────────── Dash ─────────────────────────
    [Header("Dash Settings")]
    public float dashDuration = 0.2f;
    public float dashForce = 25f;     // gets overwritten every dash (distance / duration)
    public float dashDistance = 1.4f;
    public float wallPadding = 0.05f;
    public int dashStaminaCost = 2;
    public int dashSpeed;             // currently unused
    public bool isDashing = false;

    float dashTimer;
    Vector2 dashDirection;
    RaycastHit2D[] dashHits = new RaycastHit2D[5];

    [Header("Other Settings")]
    public bool canAct = true;
    public bool regenHealth = false;
    public float healthRegenPercent = 3; // percent of max health healed every second

    [Header("Getting Hit")]
    public float invincibleTime = 0.5f;
    public float pushBackSpeed = 1.5f;
    public float pushBackTime = 0.08f;
    float invincibleTimer;
    float pushBackTimer;
    Vector2 pushBackDirection;

    [Header("Camera Controls")]
    public bool newCamControls = true;
    float mouseSensitivity = 0.15f;
    float mouseDeadzone = 0.5f;
    Vector2 accumulatedMouseDelta;

    // ───────────────────────── Input ─────────────────────────
    PlayerInput playerInput;
    InputAction move;
    InputAction attackMain;
    InputAction attackOff;
    InputAction dash;
    InputAction sprint;
    Vector2 moveDirection = Vector2.zero;
    bool inputFocused;
    bool inputPaused;

    /// <summary>
    /// The speed the player moves at right now: walkSpeed (base + Agility bonus), times the
    /// sprint multiplier while sprinting. Calculated on demand so nothing can get out of sync.
    /// </summary>
    public float CurrentSpeed => isSprinting ? walkSpeed * sprintMultiplier : walkSpeed;

    // ───────────────────────── Unity lifecycle ─────────────────────────
    /// <summary>
    /// Runs once when the object is created. Grabs the components this script needs
    /// and creates the input object (inputs are enabled later in OnEnable).
    /// </summary>
    private void Awake()
    {
        caster = GetComponent<SpellCasting>();
        rb = GetComponent<Rigidbody2D>();
        meleeAttack = GetComponent<PlayerMeleeAttack>();
        ConfigureCombatRoot();
        if (offHand != null) offHandAnchor = offHand.transform.localPosition;
        aim = Instantiate(Resources.Load<spellAim>("spellAim"), CombatTransform);
        inputFocused = Application.isFocused;
        playerInput = new PlayerInput();
    }

    void ConfigureCombatRoot()
    {
        if (combatRoot == null || combatRoot.parent != transform) return;
        combatRoot.localRotation = Quaternion.Euler(0f, 0f, -facingAngleOffset);
        Vector3 scale = transform.localScale;
        combatRoot.localScale = new Vector3(
            Mathf.Approximately(scale.x, 0f) ? 1f : 1f / scale.x,
            Mathf.Approximately(scale.y, 0f) ? 1f : 1f / scale.y,
            Mathf.Approximately(scale.z, 0f) ? 1f : 1f / scale.z);
    }

    /// <summary>
    /// Runs once before the first frame. Calculates stats from the leveling system,
    /// fills health/stamina/mana to full, and locks the cursor if the new camera controls are on.
    /// </summary>
    void Start()
    {
        updatePlayerStats();
        health = maxHealth;
        stamina = maxStamina;
        mana = maxMana;

        if (newCamControls)
        {
            Cursor.lockState = CursorLockMode.Locked; // centers and locks the cursor
            Cursor.visible = false;
        }
    }

    /// <summary>
    /// Runs when this script is enabled. Turns on the input actions and subscribes the attack handlers.
    /// Dash and sprint are only subscribed later, in activateSkills(), once the player unlocks them.
    /// </summary>
    private void OnEnable()
    {
        playerInput.Enable();
        move = playerInput.PlayerGame.Movement;

        attackMain = playerInput.PlayerGame.Attack_MainHand;
        attackOff = playerInput.PlayerGame.Attack_OffHand;
        attackMain.started += mainHandPressed;
        attackMain.canceled += mainHandReleased;
        attackOff.started += offHandPressed;
        attackOff.canceled += offHandReleased;

        // skills (these get hooked up in activateSkills once unlocked)
        dash = playerInput.PlayerGame.Dash;
        sprint = playerInput.PlayerGame.Sprint;
    }

    /// <summary>
    /// Runs when this script is disabled. Unsubscribes every input handler and cancels any
    /// attack in progress, then turns the input actions off.
    /// </summary>
    private void OnDisable()
    {
        isSprinting = false;
        isDashing = false;
        dash.performed -= Dash;
        sprint.started -= heldSprint;
        sprint.canceled -= releaseSprint;

        // disabling an action also sends canceled, so stop listening before disabling it
        meleeAttack?.CancelAttack();
        attackMain.started -= mainHandPressed;
        attackMain.canceled -= mainHandReleased;
        attackOff.started -= offHandPressed;
        attackOff.canceled -= offHandReleased;
        aimingSpell = false;
        playerInput.Disable();
    }

    /// <summary>Runs when the object is destroyed. Frees the input object so it doesn't leak.</summary>
    private void OnDestroy()
    {
        playerInput?.Dispose();
    }

    /// <summary>
    /// Unity calls this when the game window gains or loses focus. Remembers the focus state
    /// and cancels any attack in progress if focus was lost.
    /// </summary>
    /// <param name="focused">True if the game window now has focus.</param>
    private void OnApplicationFocus(bool focused)
    {
        inputFocused = focused;
        if (!focused) meleeAttack?.CancelAttack();
    }

    /// <summary>
    /// Unity calls this when the application is paused or resumed. Remembers the pause state
    /// and cancels any attack in progress if the game was paused.
    /// </summary>
    /// <param name="paused">True if the application is now paused.</param>
    private void OnApplicationPause(bool paused)
    {
        inputPaused = paused;
        if (paused) meleeAttack?.CancelAttack();
    }

    /// <summary>
    /// Runs every frame. Reads movement input, collects mouse movement for turning,
    /// drains stamina while sprinting, and applies health regen if unlocked.
    /// </summary>
    void Update()
    {
        if (pauseMenu.GameIsPaused)
        {
            accumulatedMouseDelta = Vector2.zero;
            return;
        }

        moveDirection = canAct ? move.ReadValue<Vector2>() : Vector2.zero;

        if (canAct && newCamControls && Mouse.current != null)
        {
            // accumulate every frame so no movement is lost between physics steps
            accumulatedMouseDelta += Mouse.current.delta.ReadValue();
        }

        HandleSprintStamina();

        if (aimingSpell)
        {
            if (activeSpell != null && canAct) aim.show(CombatTransform, activeSpell);
            else aim.hide();
        }

        if (invincibleTimer > 0)
            invincibleTimer -= Time.deltaTime;

        if (regenHealth)
            heal(maxHealth * healthRegenPercent / 100f * Time.deltaTime);
    }

    /// <summary>
    /// Runs every physics step. Turns the player, then either continues an active dash
    /// or moves the player based on the current movement input and speed.
    /// </summary>
    void FixedUpdate()
    {
        HandleRotation();

        // pushed back after getting hit
        if (pushBackTimer > 0)
        {
            pushBackTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = pushBackDirection * pushBackSpeed;
            return;
        }

        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = dashDirection * dashForce;

            if (dashTimer <= 0)
                isDashing = false;

            return; // no normal movement while dashing
        }

        // player WASD movement
        rb.linearVelocity = moveDirection * CurrentSpeed;
    }

    // ───────────────────────── Movement helpers ─────────────────────────

    /// <summary>
    /// Drains stamina while sprinting, and stops the sprint when stamina runs out.
    /// Does nothing if the player isn't sprinting.
    /// </summary>
    void HandleSprintStamina()
    {
        if (!isSprinting) return;

        Stamina_System staminaSystem = Stamina_System.Instance;
        staminaSystem.ConsumeStamina(sprintStaminaCost * Time.deltaTime);
        if (staminaSystem.Stamina <= 0f) isSprinting = false;
    }

    /// <summary>Turns the player toward the mouse (either camera-style or direct aim).</summary>
    void HandleRotation()
    {
        if (!canAct) return;

        if (newCamControls)
        {
            Vector2 delta = accumulatedMouseDelta;
            accumulatedMouseDelta = Vector2.zero;

            if (delta.magnitude > mouseDeadzone)
            {
                float directionAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + facingAngleOffset;
                float turnAmount = delta.magnitude * mouseSensitivity; // more movement = bigger turn
                rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, directionAngle, turnAmount));
            }
        }
        else
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 direction = mousePos - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + facingAngleOffset;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    // ───────────────────────── Stats ─────────────────────────
    /// <summary>
    /// Recalculates max health, mana, stamina and walk speed from the player's stat levels.
    /// Only points above the starting level of 1 count, so a fresh character gets exactly the
    /// base values. Call this whenever a stat changes (level up, loading a save).
    /// Health keeps the same percentage of the new max, mana/stamina are clamped down if they now exceed the new max.
    /// </summary>
    public void updatePlayerStats()
    {
        Debug.Log("UPDATE PLAYER STATS");
        float oldMaxHealth = maxHealth;
        // Every stat starts at 1, so only the points added ABOVE 1 count toward scaling.
        // That way a fresh character gets exactly the base values (baseHealth, baseSpeed, etc).
        const int StartingStat = 1;
        int vit = Mathf.Max(0, LevelingSystem.Instance.getPlayerStat(Stats.Vitality) - StartingStat);
        int mag = Mathf.Max(0, LevelingSystem.Instance.getPlayerStat(Stats.Magic) - StartingStat);
        int end = Mathf.Max(0, LevelingSystem.Instance.getPlayerStat(Stats.Endurance) - StartingStat);
        int agi = Mathf.Max(0, LevelingSystem.Instance.getPlayerStat(Stats.Agility) - StartingStat);

        //maxHealth = baseHealth + multHealth * Mathf.Log(1f + healthGrowthRate * vit);
        maxHealth = baseHealth + healthGrowthRate * vit;
        //maxMana = baseMana + multMana * Mathf.Log(1f + manaGrowthRate * mag);
        maxMana = baseMana + manaGrowthRate * mag;
        //maxStamina = baseStamina + multStamina * Mathf.Log(1f + staminaGrowthRate * end);
        maxStamina = baseStamina + staminaGrowthRate * end;

        // Speed: a fresh character (Agility 1) moves at exactly baseSpeed. Each point added
        // gives a bonus that climbs fast early then flattens out, hard-capped at maxSpeedBonus.
        float speedBonus = Mathf.Min(speedMultiplier * Mathf.Log(1f + speedGrowth * agi), maxSpeedBonus);
        walkSpeed = baseSpeed + speedBonus;

        // keep the same percentage of health, so 50 out of 100 becomes 100 out of 200
        if (oldMaxHealth > 0) health = health / oldMaxHealth * maxHealth;

        // Clamp current values
        health = Mathf.Min(health, maxHealth);
        mana = Mathf.Min(mana, maxMana);
        stamina = Mathf.Min(stamina, maxStamina);
    }

    // getting hit by an enemy, the player gets pushed away from it
    public void takeDmg(int dmg, Transform attacker)
    {
        // can't get hurt again right after a hit
        if (invincibleTimer > 0) return;
        invincibleTimer = invincibleTime;

        Vector2 direction = (transform.position - attacker.position).normalized;
        pushBackDirection = direction;
        pushBackTimer = pushBackTime;
        gameFeel.Instance.playerHurt(gameObject, direction);

        takeDmg(dmg);
    }

    /// <summary>Reduces health by the given amount and kills the player if health reaches 0.</summary>
    /// <param name="dmg">How much damage to take.</param>
    public void takeDmg(int dmg)
    {
        Debug.Log(dmg);
        if (isDead) return; // already dying, the scene is about to reload
        health -= dmg;
        if (health <= 0)
            die();
    }

    /// <summary>Restores health, never going above maxHealth.</summary>
    /// <param name="value">How much health to restore.</param>
    public void heal(float value)
    {
        health = Mathf.Min(health + value, maxHealth);
    }

    const string DeathSoundPath = "Audio/SE/PlayerDeath"; // Assets/Resources/Audio/SE/PlayerDeath.mp3
    const float DeathSoundVolume = 0.5f; // 50% volume
    bool isDead;

    /// <summary>
    /// Plays the death sound on its own object that survives the scene reload,
    /// so the sound isn't cut off when the level restarts. The object removes itself afterwards.
    /// </summary>
    void PlayDeathSound()
    {
        AudioClip clip = Resources.Load<AudioClip>(DeathSoundPath);
        if (clip == null) return;

        GameObject soundObject = new GameObject("Player Death Sound");
        DontDestroyOnLoad(soundObject);
        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.ignoreListenerPause = true;
        source.PlayOneShot(clip, DeathSoundVolume);
        Destroy(soundObject, clip.length + 0.1f);
    }

    /// <summary>Handles player death: plays the death sound, saves the game, then reloads the current scene.</summary>
    void die()
    {
        isDead = true;
        PlayDeathSound();
        // dying resets the scene
        saveSystem.save(); // save first so you respawn with the same stats and items
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ───────────────────────── Attacks ─────────────────────────
    /// <summary>Input handler for pressing the main-hand attack button. Starts charging the melee attack.</summary>
    /// <param name="ctx">Input action context.</param>
    void mainHandPressed(InputAction.CallbackContext ctx)
    {
        if (inputFocused && Application.isFocused && !inputPaused && canAct && !pauseMenu.GameIsPaused)
            meleeAttack?.BeginCharge();
    }

    /// <summary>
    /// Input handler for releasing the main-hand attack button. Releases the charged attack only
    /// if the button was genuinely released (not just reset by focus loss or a disabled device);
    /// otherwise cancels the attack.
    /// </summary>
    /// <param name="ctx">Input action context.</param>
    void mainHandReleased(InputAction.CallbackContext ctx)
    {
        // only attack when the button is actually released, not when input is reset
        bool released = ctx.control is ButtonControl button && !button.isPressed
            && button.device.added && button.device.enabled;

        if (isActiveAndEnabled && inputFocused && Application.isFocused && !inputPaused
            && canAct && attackMain.enabled && released)
            meleeAttack?.ReleaseCharge();
        else
            meleeAttack?.CancelAttack();
    }

    // hold right click to aim, let go to cast
    void offHandPressed(InputAction.CallbackContext ctx)
    {
        if (activeSpell == null || !canAct) return;
        aimingSpell = true;
    }

    void offHandReleased(InputAction.CallbackContext ctx)
    {
        if (!aimingSpell) return;
        aimingSpell = false;
        aim.hide();
        offHandAttack(ctx);
    }

    /// <summary>
    /// Input handler for the off-hand attack. Casts the active spell if one is equipped
    /// and the player has enough mana, consuming the mana cost.
    /// </summary>
    /// <param name="ctx">Input action context.</param>
    void offHandAttack(InputAction.CallbackContext ctx)
    {
        if (activeSpell == null || pauseMenu.GameIsPaused) return; // no spell equipped, or game paused

        if (!canAct || Mana_System.Instance.Mana < activeSpell.manaCost)
        {
            Debug.Log("OUT OF Mana!");
            return;
        }

        Debug.Log("Attack with spell!");
        Mana_System.Instance.ConsumeMana(activeSpell.manaCost);
        caster.Cast(activeSpell);
    }

    // ───────────────────────── Skills ─────────────────────────

    /// <summary>
    /// Checks which skills are unlocked and hooks up the matching input/system.
    /// Safe to call more than once (handlers are removed before being re-added).
    /// </summary>
    public void activateSkills()
    {
        foreach (KeyValuePair<skill_SO, bool> skill in SkillSystem.Instance.skillsDictionary)
        {
            if (!skill.Value) continue; // skill isn't unlocked

            switch (skill.Key.name.ToLower())
            {
                case "dash":
                    dash.performed -= Dash;
                    dash.performed += Dash;
                    break;
                case "staminaregen":
                    Stamina_System.Instance.staminaUnlock = true;
                    break;
                case "manaregen":
                    Mana_System.Instance.manaUnlock = true;
                    break;
                case "sprint":
                    sprint.started -= heldSprint;
                    sprint.canceled -= releaseSprint;
                    sprint.started += heldSprint;
                    sprint.canceled += releaseSprint;
                    break;
                case "hpregen":
                    regenHealth = true;
                    break;
            }
        }
    }

    /// <summary>Input handler for pressing the sprint button. Starts sprinting.</summary>
    /// <param name="ctx">Input action context.</param>
    public void heldSprint(InputAction.CallbackContext ctx)
    {
        if (canAct) isSprinting = true;
    }

    /// <summary>Input handler for releasing the sprint button. Stops sprinting.</summary>
    /// <param name="ctx">Input action context.</param>
    public void releaseSprint(InputAction.CallbackContext ctx)
    {
        isSprinting = false; // CurrentSpeed goes back to walkSpeed on its own
    }

    /// <summary>
    /// Starts a dash if there's enough stamina and space. Dash distance is shortened
    /// so the player stops just before a wall instead of clipping into it.
    /// </summary>
    /// <param name="ctx">Input action context.</param>
    public void Dash(InputAction.CallbackContext ctx)
    {
        if (isDashing || !canAct || pauseMenu.GameIsPaused) return;

        dashDirection = moveDirection.normalized;
        if (dashDirection == Vector2.zero)
            dashDirection = AimDirection; // no input = dash in the direction the player is aiming

        float allowedDistance = getAllowedDashDistance(dashDirection);
        if (allowedDistance <= 0.05f) return; // wall right in front of us
        if (!Stamina_System.Instance.TrySpend(dashStaminaCost)) return;

        dashForce = allowedDistance / dashDuration;
        dashTimer = dashDuration;
        isDashing = true;

    }

    /// <summary>
    /// Casts the rigidbody in the dash direction and returns how far the player
    /// can travel before hitting something (minus a small padding).
    /// </summary>
    /// <param name="direction">The direction the player wants to dash.</param>
    /// <returns>The maximum distance the player can dash without hitting an obstacle.</returns>
    float getAllowedDashDistance(Vector2 direction)
    {
        int hitCount = rb.Cast(direction, dashHits, dashDistance);
        float allowedDistance = dashDistance;

        for (int i = 0; i < hitCount; i++)
        {
            if (dashHits[i].collider == null) continue;
            allowedDistance = Mathf.Min(allowedDistance, dashHits[i].distance - wallPadding);
        }

        return Mathf.Max(0, allowedDistance);
    }
}
