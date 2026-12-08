using UnityEngine;

[DefaultExecutionOrder(100)]
public class Stamina_System : MonoBehaviour
{
    public static Stamina_System Instance;
    //stamina
    [SerializeField] private float stamina; // this is the actual value
    public float staminaRegenRate = 3f;
    public float staminaRegenMult = 1.5f;
    [Min(0f)] public float regenDelay = 0f;
    public float LastInsufficientTime { get; private set; } = float.NegativeInfinity;
    private float regenStartsAt;
    private bool wasUsingStamina;
    private PlayerMeleeAttack melee;
    public bool staminaUnlock;
    public float Stamina // this is the property that modifies the actual value.
    {   //getter and setter.
        get { return Mathf.Clamp(stamina,0, player.maxStamina); } 
        set { stamina = Mathf.Clamp(value, 0, player.maxStamina); }
    }
    private player player;
    public void Awake()
    {
        // Check if an instance already exists
        if (Instance != null && Instance != this)
        {
            // Destroy this duplicate object immediately to enforce a single instance
            Destroy(gameObject);
            return;
        }

        // Set the active instance to this object
        Instance = this;
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<player>(); // this gets the player gameobject by tag.
        melee = player.GetComponent<PlayerMeleeAttack>();
    }

    public void Start()
    {
        Stamina = player.stamina;
    }
    private void LateUpdate()
    {
        bool active = player.isSprinting || player.isDashing || (melee != null && melee.UsingStamina);
        if (wasUsingStamina && !active) regenStartsAt = Time.time + regenDelay;
        wasUsingStamina = active;
        if (active || Time.time <= regenStartsAt || Stamina >= player.maxStamina) return;

        float elapsed = Mathf.Min(Time.deltaTime, Time.time - regenStartsAt);
        Stamina += elapsed * staminaRegenRate * (staminaUnlock ? staminaRegenMult : 1f);
    }

    public bool TrySpend(float amount)
    {
        if (amount > Stamina)
        {
            if (Time.unscaledTime - LastInsufficientTime >= 0.35f)
                LastInsufficientTime = Time.unscaledTime;
            return false;
        }
        ConsumeStamina(amount);
        return true;
    }

    public float ConsumeStamina(float requested)
    {
        float paid = Mathf.Clamp(requested, 0f, Stamina);
        if (paid > 0f)
        {
            Stamina -= paid;
            regenStartsAt = Time.time + regenDelay;
        }
        return paid;
    }
    
}
