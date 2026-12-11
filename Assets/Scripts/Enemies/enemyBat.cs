using System.Collections.Generic;
using UnityEngine;

// Bat: flies around the player at a short distance and blows gusts of wind at them.
//
// It repeats this loop:
//   Hover   - flutters around the player, keeping about hoverDistance away (no hugging).
//   Windup  - stops, flaps faster, backs up a little and wind gathers in front of it. It stops turning near the end, so the player can dodge.
//   Gust    - one wind wave flies out. If its hitbox touches the player, they get hurt and pushed back.
//             The bat is blown backwards a little by its own gust.
//   Recover - backs off, then goes back to hovering until the cooldown is over.
public class enemyBat : enemyBase
{
    private enum State { Hover, Windup, Gust, Recover }

    [Header("Movement")]
    public float speed = 1f;
    [SerializeField] private float facingAngleOffset;
    [Tooltip("The bat tries to stay about this far from the player.")]
    [SerializeField, Min(0f)] private float hoverDistance = 0.35f;
    [Tooltip("How much the bat flutters from side to side while hovering.")]
    [SerializeField, Min(0f)] private float flutter = 0.6f;

    [Header("Wind Attack")]
    public int damage = 3;
    [Tooltip("The bat starts its attack when the player is this close.")]
    [SerializeField, Min(0f)] private float attackRange = 0.5f;
    [Tooltip("Time between the start of one gust and the next.")]
    [SerializeField, Min(0f)] private float cooldown = 1.6f;
    [Tooltip("How long the bat charges up before the gust. Longer = easier to dodge.")]
    [SerializeField, Min(0.01f)] private float windupTime = 0.5f;
    [Tooltip("The bat keeps turning towards the player for this part of the windup, then locks its aim.")]
    [SerializeField, Range(0f, 1f)] private float aimLockAt = 0.6f;
    [SerializeField, Min(0.01f)] private float gustTime = 0.3f;
    [SerializeField, Min(0f)] private float recoverTime = 0.35f;
    [Tooltip("How far the gust reaches.")]
    [SerializeField, Min(0f)] private float gustRange = 0.55f;

    [Header("Wind Visuals")]
    [Tooltip("The wind sprite in front of the bat (the Attack child).")]
    [SerializeField] private SpriteRenderer windSprite;
    [SerializeField] private Sprite[] windFrames;
    [Tooltip("Particles spawned on the player when the gust hits (same as the player's wind spell).")]
    [SerializeField] private GameObject windImpact;
    [SerializeField] private AudioClip windSound;
    [SerializeField] private Color windColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private float hitShake = 0.04f;
    [Tooltip("Draw the hitboxes (Scene view, or Game view with Gizmos turned on).")]
    [SerializeField] private bool showHitboxes = true;

    private State state = State.Hover;
    private float stateTime, nextAttackTime;
    private bool hitThisGust;
    private Vector2 aim = Vector2.right;
    private float flutterSeed;
    private Vector3 restScale, windRestScale;
    private Collider2D playerCollider;
    private GameObject wave;
    private SpriteRenderer waveRenderer;
    private Vector2 waveOrigin;
    private Vector3 waveBaseScale;
    private readonly List<Collider2D> hits = new List<Collider2D>();

    protected override void Awake()
    {
        base.Awake();
        restScale = transform.localScale;
        flutterSeed = Random.value * 10f;

        if (windSprite != null)
        {
            // this script animates the wind sprite itself, so the old attack animator is turned off
            Animator oldAnimator = windSprite.GetComponent<Animator>();
            if (oldAnimator != null) oldAnimator.enabled = false;
            windRestScale = windSprite.transform.localScale;
            windSprite.enabled = false;
        }
    }

    void FixedUpdate()
    {
        if (player == null || health <= 0) return;
        if (playerCollider == null) playerCollider = player.GetComponent<Collider2D>();

        // getting hit or staggered cancels the attack
        if (IsKnockedBack)
        {
            if (state != State.Hover) ResetAttack();
            return;
        }

        if (!aggroed)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 toPlayer = PlayerPoint() - (Vector2)transform.position;
        float distance = toPlayer.magnitude;
        Vector2 dirToPlayer = distance > 0.0001f ? toPlayer / distance : Forward();

        if (distance > aggroRange)
        {
            aggroed = false;
            ResetAttack();
            rb.linearVelocity = Vector2.zero;
            return;
        }

        stateTime += Time.fixedDeltaTime;
        switch (state)
        {
            case State.Hover: TickHover(distance, dirToPlayer); break;
            case State.Windup: TickWindup(dirToPlayer); break;
            case State.Gust: TickGust(); break;
            case State.Recover: TickRecover(distance, dirToPlayer); break;
        }
    }

    // Flutter around the player, staying about hoverDistance away. Attack when ready.
    private void TickHover(float distance, Vector2 dirToPlayer)
    {
        FaceTowards(dirToPlayer);
        rb.linearVelocity = HoverVelocity(distance, dirToPlayer);

        if (Time.time >= nextAttackTime && distance <= attackRange)
        {
            SetState(State.Windup);
            aim = dirToPlayer;
        }
    }

    // Charge up: flap faster, back up slowly, wind gathers in front of the bat.
    private void TickWindup(Vector2 dirToPlayer)
    {
        float progress = Mathf.Clamp01(stateTime / windupTime);

        if (progress < aimLockAt)
        {
            aim = dirToPlayer;
            FaceTowards(dirToPlayer);
        }
        rb.linearVelocity = -aim * speed * 0.2f;

        // wings flap faster and faster
        float flap = Mathf.Sin(stateTime * Mathf.Lerp(20f, 55f, progress)) * 0.08f * progress;
        transform.localScale = new Vector3(restScale.x * (1f - flap), restScale.y * (1f + flap), restScale.z);

        // wind sucked in: frames play backwards, it grows and fades in
        if (windSprite != null && windFrames.Length > 0)
        {
            windSprite.enabled = true;
            int frame = windFrames.Length - 1 - Mathf.Min(windFrames.Length - 1, (int)(progress * windFrames.Length));
            windSprite.sprite = windFrames[frame];
            windSprite.transform.localScale = windRestScale * Mathf.Lerp(0.4f, 1.1f, progress);
            Color c = windColor;
            c.a = Mathf.Lerp(0.1f, 0.9f, progress);
            windSprite.color = c;
        }

        if (progress >= 1f) StartGust();
    }

    private void StartGust()
    {
        SetState(State.Gust);
        hitThisGust = false;
        nextAttackTime = Time.time + cooldown;
        transform.localScale = restScale;
        if (windSprite != null) windSprite.enabled = false;

        if (gameFeel.Instance != null) gameFeel.Instance.playSound(windSound, 0.7f);
        SpawnWave();
    }

    // One wind wave flies out. Its hitbox is the wave sprite's own box, so what you see is what hits.
    private void TickGust()
    {
        // the bat gets blown back by its own gust
        rb.linearVelocity = -aim * speed * 1.2f;

        float k = Mathf.Clamp01(stateTime / gustTime);
        UpdateWave(k);

        if (!hitThisGust && k < 0.85f && WaveTouchesPlayer())
        {
            hitThisGust = true;
            global::player target = player.GetComponent<global::player>();
            if (target != null) target.takeDmg(damage, transform); // also pushes the player away from the bat
            if (gameFeel.Instance != null)
            {
                gameFeel.Instance.spawn(windImpact, PlayerPoint(), aim);
                gameFeel.Instance.shake(aim, hitShake);
            }
        }

        if (stateTime >= gustTime)
        {
            DestroyWave();
            SetState(State.Recover);
        }
    }

    // Back off from the player before hovering again.
    private void TickRecover(float distance, Vector2 dirToPlayer)
    {
        FaceTowards(dirToPlayer);
        Vector2 velocity = HoverVelocity(distance, dirToPlayer);
        if (distance < hoverDistance) velocity = -dirToPlayer * speed;
        rb.linearVelocity = velocity;
        if (stateTime >= recoverTime) SetState(State.Hover);
    }

    // Move to hoverDistance from the player and flutter sideways a bit.
    private Vector2 HoverVelocity(float distance, Vector2 dirToPlayer)
    {
        float inOut = Mathf.Clamp((distance - hoverDistance) * 4f, -1f, 1f);
        Vector2 side = new Vector2(-dirToPlayer.y, dirToPlayer.x) * Mathf.Sin(Time.time * 2f + flutterSeed) * flutter;
        return (dirToPlayer * inOut + side) * speed;
    }

    private void SpawnWave()
    {
        DestroyWave();
        if (windSprite == null || windFrames.Length == 0) return;
        waveOrigin = (Vector2)transform.position + aim * 0.1f;
        wave = new GameObject("Bat Gust");
        Destroy(wave, gustTime + 0.1f); // cleans up even if the bat dies halfway
        wave.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        waveRenderer = wave.AddComponent<SpriteRenderer>();
        waveRenderer.sharedMaterial = windSprite.sharedMaterial;
        waveRenderer.sortingLayerID = windSprite.sortingLayerID;
        waveRenderer.sortingOrder = windSprite.sortingOrder + 1;
        waveBaseScale = windSprite.transform.lossyScale;
        waveBaseScale.z = 1f;
        UpdateWave(0f);
    }

    // k goes from 0 (just blown) to 1 (end of the gust).
    // The wave flies out, grows, plays the wind frames and fades away.
    private void UpdateWave(float k)
    {
        if (wave == null) return;
        float eased = 1f - (1f - k) * (1f - k); // fast at first, then slows down
        wave.transform.position = waveOrigin + aim * (gustRange * eased);
        wave.transform.localScale = waveBaseScale * Mathf.Lerp(0.8f, 2.2f, eased);
        waveRenderer.sprite = windFrames[Mathf.Min(windFrames.Length - 1, (int)(k * windFrames.Length))];
        Color c = windColor;
        c.a = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
        waveRenderer.color = c;
    }

    private void DestroyWave()
    {
        if (wave != null) Destroy(wave);
        wave = null;
        waveRenderer = null;
    }

    // The wave's hitbox in the world: the box around its current sprite frame.
    private bool GetWaveBox(out Vector2 center, out Vector2 size, out float angle)
    {
        center = Vector2.zero; size = Vector2.zero; angle = 0f;
        if (wave == null || waveRenderer == null || waveRenderer.sprite == null) return false;
        Bounds b = waveRenderer.sprite.bounds;
        Vector3 scale = wave.transform.lossyScale;
        center = wave.transform.TransformPoint(b.center);
        size = new Vector2(b.size.x * Mathf.Abs(scale.x), b.size.y * Mathf.Abs(scale.y));
        angle = wave.transform.eulerAngles.z;
        return true;
    }

    private bool WaveTouchesPlayer()
    {
        if (playerCollider == null || !GetWaveBox(out Vector2 center, out Vector2 size, out float angle)) return false;
        hits.Clear();
        Physics2D.OverlapBox(center, size, angle, new ContactFilter2D().NoFilter(), hits);
        return hits.Contains(playerCollider);
    }

    // Hitbox view. In the Scene view, or in the Game view with the Gizmos button turned on.
    //   cyan circle   = where the bat likes to hover
    //   yellow circle = how close the player must be for the bat to start an attack
    //   red box       = the gust's hitbox right now (grey once it has already hit)
    //   white boxes   = where the gust starts and ends (shown when there is no gust)
    void OnDrawGizmos()
    {
        if (!showHitboxes) return;
        Vector3 pos = transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(pos, hoverDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pos, attackRange);

        if (GetWaveBox(out Vector2 center, out Vector2 size, out float angle))
        {
            DrawBox(center, size, angle, hitThisGust ? Color.gray : Color.red);
            return;
        }

        // preview of the gust's path, using the facing direction and the first and last frames
        if (windFrames == null || windFrames.Length == 0 || windFrames[0] == null || windSprite == null) return;
        Vector2 dir = Forward();
        float dirAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Vector3 baseScale = windSprite.transform.lossyScale;
        Vector2 origin = (Vector2)pos + dir * 0.1f;
        Sprite first = windFrames[0];
        Sprite last = windFrames[windFrames.Length - 1] != null ? windFrames[windFrames.Length - 1] : first;
        PreviewBox(first, origin, dirAngle, baseScale * 0.8f);
        PreviewBox(last, origin + dir * gustRange, dirAngle, baseScale * 2.2f);
    }

    private static void PreviewBox(Sprite sprite, Vector2 position, float angle, Vector3 scale)
    {
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        Vector2 center = position + (Vector2)(rot * Vector3.Scale(sprite.bounds.center, scale));
        Vector2 size = new Vector2(sprite.bounds.size.x * Mathf.Abs(scale.x), sprite.bounds.size.y * Mathf.Abs(scale.y));
        DrawBox(center, size, angle, Color.white);
    }

    private static void DrawBox(Vector2 center, Vector2 size, float angle, Color color)
    {
        Gizmos.color = color;
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.matrix = old;
    }

    private void SetState(State next)
    {
        state = next;
        stateTime = 0f;
    }

    private void ResetAttack()
    {
        SetState(State.Hover);
        DestroyWave();
        transform.localScale = restScale;
        if (windSprite != null) windSprite.enabled = false;
    }

    private void FaceTowards(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + facingAngleOffset;
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.Euler(0, 0, angle),
            180f * Time.fixedDeltaTime * turnSpeed
        );
    }

    private Vector2 Forward()
    {
        return Quaternion.Euler(0f, 0f, -facingAngleOffset) * transform.right;
    }

    private Vector2 PlayerPoint()
    {
        if (playerCollider != null) return playerCollider.bounds.center;
        return player.transform.position;
    }
}
