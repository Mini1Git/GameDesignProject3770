using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using System.Linq;
public class player : MonoBehaviour
{
    
    public SpellCasting caster;
    public spell_SO activeSpell; // this is the scriptable object that has all of the data of the currrently active spell.
    Rigidbody2D rb;
    float originalSpeed;
    [Header("Player Settings")]
    public float speed = 10;
    float baseSpeed;
    public bool isSprinting;
    public float sprintMultiplier;
    public float sprintStaminaCost;
    public float health = 10;
    public float maxHealth = 10;
    
    public float stamina = 10;
    public float maxStamina = 10;
    
    public float mana = 10;
    public float maxMana = 10;
    

    [Header("Stat Scaling")]
    public float baseHealth = 1f;   // Guaranteed value at 0 Vitality
    public float multHealth = 15f;  // Controls overall scale of gains
    public float healthGrowthRate = 0.5f; // Higher = faster early-game jump, earlier soft cap

    public float baseMana = 1f;
    public float multMana = 15f;
    public float manaGrowthRate = 0.5f;

    public float baseStamina = 1f;
    public float multStamina = 15f;
    public float staminaGrowthRate = 0.5f;


    public GameObject mainHand;
    public GameObject offHand;
    public bool canAct = true;
    [Header("Dash Settings")]
    public float dashDuration = 0.2f;
    public float dashForce = 25f;
    public float dashDistance = 1.4f;
    public float wallPadding = 0.05f;

    private float dashTimer;
    private Vector2 dashDirection;

    private RaycastHit2D[] dashHits = new RaycastHit2D[5];
    public bool isDashing = false;
    public int dashSpeed;
    public int dashStaminaCost = 2;
    public float speedIncrement = 0.1f;

    PlayerInput playerInput;
    InputAction move;
    InputAction attackMain;
    InputAction attackOff;
    InputAction dash;
    InputAction sprint;
    Vector2 moveDirection = Vector2.zero;
    PlayerMeleeAttack meleeAttack;
    bool inputFocused;
    bool inputPaused;
    [Header("Other Settings")]

    public bool regenHealth = false;
    public float healthRegenAmount = 1;

    [Header("Camera Controls")]
    public bool newCamControls = true;
    private float mouseSensitivity = 0.15f; 
    private float mouseDeadzone = 0.5f;      
    Vector2 accumulatedMouseDelta;

    private void Awake()
    {
        originalSpeed = speed;
        baseSpeed = speed;
        caster = GetComponent<SpellCasting>();
        rb = GetComponent<Rigidbody2D>(); // get the rigidbody on the game Object.
        meleeAttack = GetComponent<PlayerMeleeAttack>();
        inputFocused = Application.isFocused;
        playerInput = new PlayerInput();


    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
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
    
    private void OnEnable() // when this script is enabled.
    {
        playerInput.Enable();
        move = playerInput.PlayerGame.Movement;
        
        attackMain = playerInput.PlayerGame.Attack_MainHand;
        attackOff = playerInput.PlayerGame.Attack_OffHand;

        //triggers
        attackMain.started += mainHandPressed;
        attackMain.canceled += mainHandReleased;
        attackOff.performed += offHandAttack; 

        //skills
        dash = playerInput.PlayerGame.Dash;
        sprint = playerInput.PlayerGame.Sprint;

    }

    private void OnDisable() // when this script is disabled.
    {
        //skills
        dash.performed -= Dash;
        sprint.started -= heldSprint;
        sprint.canceled -= releaseSprint;
        // disabling an action also sends canceled, so stop listening before disabling it
        meleeAttack?.CancelAttack();
        attackMain.started -= mainHandPressed;
        attackMain.canceled -= mainHandReleased;
        attackOff.performed -= offHandAttack;
        playerInput.Disable();
    }

    private void OnDestroy()
    {
        playerInput?.Dispose();
    }

    private void OnApplicationFocus(bool focused)
    {
        inputFocused = focused;
        if (!focused) meleeAttack?.CancelAttack();
    }

    private void OnApplicationPause(bool paused)
    {
        inputPaused = paused;
        if (paused) meleeAttack?.CancelAttack();
    }


    // Update is called once per frame
    void Update()
    {
        moveDirection = move.ReadValue<Vector2>();

        if (newCamControls && Mouse.current != null)
        {
            // accumulate every frame so no movement is lost between physics steps
            accumulatedMouseDelta += Mouse.current.delta.ReadValue();
        }

        //sprinting logic 
        if (isSprinting && 0 < Stamina_System.Instance.Stamina)
        {
            Stamina_System.Instance.ConsumeStamina(sprintStaminaCost * Time.deltaTime);

            speed = baseSpeed * sprintMultiplier;
        }
        else
        {
            isSprinting = false;
            speed = baseSpeed;
        }

        if (regenHealth)
        {
            heal(healthRegenAmount * Time.deltaTime);
        }
    }

    
    void FixedUpdate()
    {
        //note, this movement code uses new input system


        if (newCamControls)
        {
            Vector2 delta = accumulatedMouseDelta;
            accumulatedMouseDelta = Vector2.zero;

            if (canAct && delta.magnitude > mouseDeadzone)
            {
                float directionAngle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                float turnAmount = delta.magnitude * mouseSensitivity; // more movement = bigger turn

                float newAngle = Mathf.MoveTowardsAngle(rb.rotation, directionAngle, turnAmount);
                rb.MoveRotation(newAngle);
            }
        }
        else
        {
            //makes the player face the mouse
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 direction = mousePos - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (canAct) transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;

            rb.linearVelocity = dashDirection * dashForce;

            if (dashTimer <= 0)
            {
                isDashing = false;
            }

            return;
        }


        //player WASD movement
        rb.linearVelocity = new Vector2(moveDirection.x * speed, moveDirection.y * speed);
    }


    public void updatePlayerStats()
    {

        Debug.Log("UPDATE PLAYER STATS");
        int vit = LevelingSystem.Instance.getPlayerStat(Stats.Vitality);
        int mag = LevelingSystem.Instance.getPlayerStat(Stats.Magic);
        int end = LevelingSystem.Instance.getPlayerStat(Stats.Endurance);
        int agi = LevelingSystem.Instance.getPlayerStat(Stats.Agility);

        maxHealth = baseHealth + multHealth * Mathf.Log(1f + healthGrowthRate * vit);
        maxMana = baseMana + multMana * Mathf.Log(1f + manaGrowthRate * mag);
        maxStamina = baseStamina + multStamina * Mathf.Log(1f + staminaGrowthRate * end);

        // Speed: starts at 1 (at 0 Agility), climbs fast early, soft-caps at 6
        baseSpeed = Mathf.Clamp(1f + 1.5f * Mathf.Log(1f + 0.4f * agi), 1f, 6f);
        speed = baseSpeed;

        // Clamp current values
        health = Mathf.Min(health, maxHealth);
        mana = Mathf.Min(mana, maxMana);
        stamina = Mathf.Min(stamina, maxStamina);

    }

    void mainHandPressed(InputAction.CallbackContext ctx)
    {
        if (inputFocused && Application.isFocused && !inputPaused && canAct)
            meleeAttack?.BeginCharge();
    }

    void mainHandReleased(InputAction.CallbackContext ctx)
    {
        // only attack when the button is released, not when input is reset
        bool released = ctx.control is ButtonControl button && !button.isPressed
            && button.device.added && button.device.enabled;
        if (isActiveAndEnabled && inputFocused && Application.isFocused && !inputPaused
            && canAct && attackMain.enabled && released)
            meleeAttack?.ReleaseCharge();
        else
            meleeAttack?.CancelAttack();
    }

    void offHandAttack(InputAction.CallbackContext ctx)
    {
        if (activeSpell == null) return; // no spell in the active spell slot

        if (!canAct || Mana_System.Instance.Mana < activeSpell.manaCost)
        {
            Debug.Log("OUT OF Mana!");
            return;
        }

        Debug.Log("Attack with spell!");
        Mana_System.Instance.ConsumeMana(activeSpell.manaCost);
        caster.Cast(activeSpell);
    }

    public void takeDmg(int dmg)
    {
        health -= dmg;
        if(health <= 0)
        {
            die();
        }
    }

    public void heal(float value)
    {
        health += value;
        if(health >= maxHealth)
        {
            health = maxHealth;
        }
    }

    void die()
    {
        //dying resets the scene
        saveSystem.save(); // save first so you respawn with the same stats and items
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void activateSkills() // this function checks if the player has skills unlocked (hard coded), and if they do, can later implement the skills.
    {
        // the dictionary is responsible to see what skills are available to the player.
        foreach (KeyValuePair<skill_SO, bool> skill in SkillSystem.Instance.skillsDictionary)
        {
            if (skill.Value == true)
            { // check if the player currently has it unlocked.
                string skillName = skill.Key.name.ToLower();
                switch (skillName) // using switch case here for easier management
                {
                    case "dash":
                        Debug.Log("DASHING ABILITY");
                        //assign dashing button to Dash function.
                        dash.performed += Dash;
                        break;
                    case "staminaregen":
                        Stamina_System.Instance.staminaUnlock = true;
                        break;
                    case "manaregen":
                        Mana_System.Instance.manaUnlock = true;
                        break;
                    case "sprint":
                        sprint.started += heldSprint;
                        sprint.canceled += releaseSprint;
                        break;
                    case "hpregen":
                        
                        regenHealth = true;
                        
                        break;
                }
                
            }

        }
    }
    /// <summary>
    /// Handles dashing by checking stamina, dash availability, direction, and nearby obstacles.
    /// Starts the dash if enough space and stamina are available.
    /// </summary>
    /// <param name="ctx">Input action context.</param>
    public void Dash(InputAction.CallbackContext ctx)
    {
        if (dashStaminaCost > Stamina_System.Instance.Stamina)
            return;

        if (isDashing || !canAct)
            return;

        dashDirection = moveDirection.normalized;

        if (dashDirection == Vector2.zero)
            dashDirection = transform.right;

        float allowedDistance = getAllowedDashDistance(dashDirection);

        if (allowedDistance <= 0.05f)
            return;

        dashForce = allowedDistance / dashDuration;

        isDashing = true;
        dashTimer = dashDuration;

        Stamina_System.Instance.ConsumeStamina(dashStaminaCost);
    }
    /// <summary>
    /// Checks for obstacles in the dash direction and calculates the max dash distance without hitting an obstacle.
    /// </summary>
    /// <param name="direction">The direction the player wants to dash.</param>
    /// <returns>The maximum distance the player can dash without hitting an obstacle.</returns>
    private float getAllowedDashDistance(Vector2 direction)
    {
        // Check if there are any obstacles in the dash direction
        int hitCount = rb.Cast(direction, dashHits, dashDistance);

        // Assume the player can travel the full dash distance
        float allowedDistance = dashDistance;

        // Check every obstacle detected
        for (int i = 0; i < hitCount; i++)
        {
            // Skip if no collider was detected
            if (dashHits[i].collider == null)
                continue;

            // Get the distance to the obstacle
            float distance = dashHits[i].distance;

            // Stop the dash slightly before hitting the obstacle
            allowedDistance = Mathf.Min(
                allowedDistance,
                distance - wallPadding
            );
        }

        // Prevent negative dash distances
        return Mathf.Max(0, allowedDistance);
    }

    public void heldSprint(InputAction.CallbackContext ctx)
    {
        if (ctx.started)
            isSprinting = true;
    }

    public void releaseSprint(InputAction.CallbackContext ctx)
    {
        isSprinting = false;
        speed = originalSpeed;
    }
}
