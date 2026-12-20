using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using TMPro;

// Undead Priest, level 4 boss. Doesn't walk, it loops:
//   charge a deadly spell for chargeTime seconds (blue eyes, pulsing blue) and summon weak skeletons
//   -> if the player hits it hitsToInterrupt times during the charge, the spell is cancelled and it is stunned
//   -> the last few seconds count down on screen with a gong each second
//   -> if the charge finishes, the player's health is set to 0
//   -> teleports around the boss room, then charges again

public class priestBoss : enemyBase
{
    [Header("Sprites")]
    public SpriteRenderer body;
    public Sprite idleSprite;
    [Tooltip("Shown while charging the spell")]
    public Sprite chargingSprite;
    [Tooltip("Extra sprites that fade and pulse with the body, e.g. the staff")]
    public SpriteRenderer[] extraSprites;

    [Header("Fight Start")]
    [Tooltip("The priest only starts once it is on screen and no wall is between it and the player")]
    public float screenEdgeMargin = 0.05f;
    [Tooltip("Seconds after the fight starts before the first charge")]
    public float startDelay = 1.5f;

    [Header("Charge Attack")]
    [Tooltip("Seconds the spell takes to charge. When it finishes the player's health goes to 0")]
    public float chargeTime = 10f;
    [Tooltip("Hits needed during the charge to cancel it")]
    public int hitsToInterrupt = 5;
    [Tooltip("Seconds the priest stands still after its charge is cancelled before teleporting away (0 = teleports straight away)")]
    public float stunTime = 0f;
    public Color chargeColor = new Color(0.45f, 0.75f, 1f, 1f);
    [Tooltip("How fast the blue pulse is at the start and at the end of the charge (pulses per second)")]
    public float pulseSpeedStart = 1.5f;
    public float pulseSpeedEnd = 8f;

    [Header("Countdown")]
    [Tooltip("The countdown starts when this many seconds of the charge are left, and ticks down to 0")]
    public int countdownFrom = 5;
    [Tooltip("Played on every number of the countdown")]
    public AudioClip gongSound;
    [Range(0f, 1f)] public float gongVolume = 0.5f;
    public float countdownTextSize = 180f;
    public Color countdownColor = new Color(0.6f, 0.85f, 1f, 1f);
    [Tooltip("How big a new number pops in before shrinking to normal size")]
    public float countdownPop = 1.5f;

    [Header("Summon")]
    public enemyBase skeletonPrefab;
    public int minSkeletons = 5;
    public int maxSkeletons = 8;
    [Tooltip("Skeletons appear between these distances from the priest")]
    public float summonMinDistance = 0.5f;
    public float summonMaxDistance = 1.1f;
    [Tooltip("No more skeletons are summoned while this many are still alive")]
    public int maxAliveSkeletons = 16;

    [Header("Teleport")]
    [Tooltip("Spots in the boss room the priest can teleport to")]
    public Transform[] teleportPoints;
    [Tooltip("How many times it teleports between two charges")]
    public int teleportsBetweenCharges = 2;
    [Tooltip("When it's not charging, it teleports away after taking this many hits")]
    public int hitsToTeleport = 3;
    [Tooltip("Seconds it waits after each teleport")]
    public float timeAfterTeleport = 2f;
    [Tooltip("It won't teleport to a spot closer than this to the player")]
    public float minDistanceFromPlayer = 1f;
    public float fadeTime = 0.3f;

    public bool IsCharging => charging;

    private bool charging;
    private bool dead;
    private int hitsTaken;
    private int dodgeHits;
    private int lastHealth;
    private Coroutine fightLoop;
    private Collider2D[] ownColliders;
    private readonly List<enemyBase> summoned = new List<enemyBase>();

    protected override void Awake()
    {
        base.Awake();
        if (body == null) body = GetComponent<SpriteRenderer>();
        ownColliders = GetComponentsInChildren<Collider2D>(true);
        lastHealth = health;
        showIdle();
    }

    private new void OnDisable()
    {
        base.OnDisable();
        // coroutines stop when the object is turned off, so start fresh when it comes back
        fightLoop = null;
        charging = false;
        hideCountdown();
        if (!dead)
        {
            showIdle();
            setAlpha(1f);
            setCollidersEnabled(true);
        }
    }

    void Update()
    {
        if (dead) return;
        if (health <= 0)
        {
            onDeath();
            return;
        }
        if (player == null) return;

        if (!aggroed && canSeePlayer())
            aggroed = true;
        if (aggroed && fightLoop == null)
            fightLoop = StartCoroutine(fight());

        if (charging) pulse();
        animateCountdown();
    }

    void FixedUpdate()
    {
        if (dead || player == null) return;

        // every time health goes down counts as one hit:
        // during the charge they count towards cancelling it, otherwise towards teleporting away
        if (health < lastHealth)
        {
            if (charging) hitsTaken++;
            else dodgeHits++;
        }
        lastHealth = health;

        if (aggroed) facePlayer();
    }

    // true once the priest is on the player's screen with no wall in between
    bool canSeePlayer()
    {
        if (Vector2.Distance(player.transform.position, transform.position) > aggroRange) return false;

        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 view = cam.WorldToViewportPoint(transform.position);
            bool onScreen = view.z > 0f
                && view.x > screenEdgeMargin && view.x < 1f - screenEdgeMargin
                && view.y > screenEdgeMargin && view.y < 1f - screenEdgeMargin;
            if (!onScreen) return false;
        }

        // walls are tilemaps, anything else (enemies, props, triggers) doesn't block the view
        foreach (RaycastHit2D hit in Physics2D.LinecastAll(transform.position, player.transform.position))
        {
            if (hit.collider.isTrigger) continue;
            if (hit.collider.GetComponentInParent<UnityEngine.Tilemaps.Tilemap>() != null) return false;
        }
        return true;
    }

    // select the priest in the Scene view (Gizmos on) to see where the player has to be for it to start:
    // the blue box is how close the player must get for the priest to be on screen,
    // the yellow circle is the furthest it will ever start from (aggroRange)
    void OnDrawGizmosSelected()
    {
        Vector3 centre = transform.position;
        Gizmos.color = Color.yellow;
        const int steps = 64;
        for (int i = 0; i < steps; i++)
        {
            float a0 = i * Mathf.PI * 2f / steps;
            float a1 = (i + 1) * Mathf.PI * 2f / steps;
            Gizmos.DrawLine(centre + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * aggroRange,
                            centre + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * aggroRange);
        }

        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        // the camera follows the player, so the priest is on screen when the player is inside this box
        float halfHeight = cam.orthographicSize * (1f - 2f * screenEdgeMargin);
        float halfWidth = cam.orthographicSize * cam.aspect * (1f - 2f * screenEdgeMargin);
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(centre, new Vector3(halfWidth * 2f, halfHeight * 2f, 0f));
    }

    IEnumerator fight()
    {
        yield return waitOrDodge(startDelay);
        while (true)
        {
            yield return charge();
            for (int i = 0; i < teleportsBetweenCharges; i++)
            {
                yield return teleport();
                yield return waitOrDodge(timeAfterTeleport);
            }
        }
    }

    // waits, but teleports away straight away if the player lands hitsToTeleport hits meanwhile
    IEnumerator waitOrDodge(float seconds)
    {
        dodgeHits = 0;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (hitsToTeleport > 0 && dodgeHits >= hitsToTeleport)
                yield return teleport();
            yield return null;
        }
    }

    IEnumerator charge()
    {
        charging = true;
        hitsTaken = 0;
        lastHealth = health;
        if (body != null && chargingSprite != null) body.sprite = chargingSprite;
        summonSkeletons();

        float timer = 0f;
        chargeProgress = 0f;
        int nextCount = countdownFrom;
        while (timer < chargeTime)
        {
            if (hitsTaken >= hitsToInterrupt)
            {
                // cancelled: back to idle and open to attacks for a moment
                charging = false;
                hideCountdown();
                showIdle();
                setTint(Color.white);
                if (stunTime > 0f) yield return waitOrDodge(stunTime);
                yield break; // the fight loop teleports next
            }
            // 5, 4, 3, 2, 1 as the seconds left pass each whole number
            float secondsLeft = chargeTime - timer;
            while (nextCount > 0 && secondsLeft <= nextCount)
            {
                showCount(nextCount);
                nextCount--;
            }
            timer += Time.deltaTime;
            chargeProgress = timer / chargeTime;
            yield return null;
        }

        charging = false;
        if (countdownFrom >= 0) showCount(0);
        showIdle();
        setTint(Color.white);
        killPlayer();
        yield return new WaitForSeconds(1f);
        hideCountdown();
    }

    private Canvas countdownCanvas;
    private TextMeshProUGUI countdownText;
    private float countdownShownAt;
    private AudioSource gongSource;

    void showCount(int number)
    {
        if (countdownText == null) buildCountdownText();
        countdownCanvas.gameObject.SetActive(true);
        countdownText.text = number.ToString();
        countdownShownAt = Time.time;
        if (gongSound != null) gongSource.PlayOneShot(gongSound, gongVolume);
    }

    void hideCountdown()
    {
        if (countdownCanvas != null) countdownCanvas.gameObject.SetActive(false);
    }

    // makes the number pop in big, then settle to its normal size
    void animateCountdown()
    {
        if (countdownText == null || !countdownCanvas.gameObject.activeSelf) return;
        float t = Mathf.Clamp01((Time.time - countdownShownAt) / 0.25f);
        float scale = Mathf.Lerp(countdownPop, 1f, 1f - (1f - t) * (1f - t));
        countdownText.rectTransform.localScale = Vector3.one * scale;
    }

    void buildCountdownText()
    {
        var canvasObject = new GameObject("PriestCountdown", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        countdownCanvas = canvasObject.GetComponent<Canvas>();
        countdownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        countdownCanvas.sortingOrder = 50;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var textObject = new GameObject("Number", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvasObject.transform, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.72f);
        rect.sizeDelta = new Vector2(400, 300);
        countdownText = textObject.GetComponent<TextMeshProUGUI>();
        countdownText.fontSize = countdownTextSize;
        countdownText.fontStyle = FontStyles.Bold;
        countdownText.alignment = TextAlignmentOptions.Center;
        countdownText.color = countdownColor;
        countdownText.outlineWidth = 0.2f;
        countdownText.outlineColor = Color.black;
        countdownText.raycastTarget = false;

        gongSource = gameObject.AddComponent<AudioSource>();
        gongSource.playOnAwake = false;
        gongSource.spatialBlend = 0f; // same volume wherever the camera is
    }

    private float chargeProgress;

    // blue pulse that gets faster as the charge gets closer to finishing
    void pulse()
    {
        float speed = Mathf.Lerp(pulseSpeedStart, pulseSpeedEnd, chargeProgress);
        float wave = (Mathf.Sin(Time.time * speed * Mathf.PI * 2f) + 1f) / 2f;
        setTint(Color.Lerp(Color.white, chargeColor, wave));
    }

    void killPlayer()
    {
        player target = player != null ? player.GetComponent<player>() : null;
        if (target == null || target.health <= 0) return;
        Vector2 direction = player.transform.position - transform.position;
        gameFeel.Instance.playerHurt(player, direction);
        // ignores the player's short invincibility after a hit
        target.takeDmg(Mathf.CeilToInt(target.health) + 1);
    }

    void summonSkeletons()
    {
        if (skeletonPrefab == null) return;
        summoned.RemoveAll(s => s == null || s.health <= 0);

        int count = Random.Range(minSkeletons, maxSkeletons + 1);
        count = Mathf.Min(count, maxAliveSkeletons - summoned.Count);
        for (int i = 0; i < count; i++)
        {
            // spread them evenly in a ring, with a bit of randomness
            float angle = (360f / count) * i + Random.Range(-15f, 15f);
            float distance = Random.Range(summonMinDistance, summonMaxDistance);
            Vector2 offset = Quaternion.Euler(0, 0, angle) * Vector2.right * distance;
            Vector3 spot = transform.position + (Vector3)offset;
            if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 0.5f, NavMesh.AllAreas))
                spot = new Vector3(hit.position.x, hit.position.y, transform.position.z);

            Vector2 toPlayer = player.transform.position - spot;
            float facing = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            enemyBase skeleton = Instantiate(skeletonPrefab, spot, Quaternion.Euler(0, 0, facing));
            skeleton.forceAggro();
            summoned.Add(skeleton);
        }
    }

    IEnumerator teleport()
    {
        dodgeHits = 0;
        Transform target = pickTeleportPoint();
        if (target == null) yield break;

        setCollidersEnabled(false);
        yield return fade(1f, 0f);
        transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
        if (rb != null) rb.position = transform.position;
        yield return fade(0f, 1f);
        setCollidersEnabled(true);
    }

    Transform pickTeleportPoint()
    {
        if (teleportPoints == null || teleportPoints.Length == 0) return null;
        List<Transform> options = new List<Transform>();
        foreach (Transform point in teleportPoints)
        {
            if (point == null) continue;
            if (Vector2.Distance(point.position, transform.position) < 0.3f) continue; // where it already is
            if (player != null && Vector2.Distance(point.position, player.transform.position) < minDistanceFromPlayer) continue;
            options.Add(point);
        }
        if (options.Count == 0) return null;
        return options[Random.Range(0, options.Count)];
    }

    IEnumerator fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            setAlpha(Mathf.Lerp(from, to, t / fadeTime));
            yield return null;
        }
        setAlpha(to);
    }

    void facePlayer()
    {
        Vector2 toPlayer = player.transform.position - transform.position;
        if (toPlayer.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.Euler(0, 0, angle), 180f * Time.fixedDeltaTime * turnSpeed);
    }

    void onDeath()
    {
        dead = true;
        charging = false;
        if (fightLoop != null) StopCoroutine(fightLoop);
        fightLoop = null;
        hideCountdown();
        showIdle();
        setTint(Color.white);
        setAlpha(1f);
        // its skeletons crumble with it
        foreach (enemyBase skeleton in summoned)
            if (skeleton != null && skeleton.health > 0) skeleton.takeDmg(skeleton.health);
        summoned.Clear();
    }

    void OnDestroy()
    {
        if (countdownCanvas != null) Destroy(countdownCanvas.gameObject);
    }

    void showIdle()
    {
        if (body != null && idleSprite != null) body.sprite = idleSprite;
    }

    void setTint(Color tint)
    {
        foreach (SpriteRenderer r in allSprites())
        {
            float alpha = r.color.a;
            r.color = new Color(tint.r, tint.g, tint.b, alpha);
        }
    }

    void setAlpha(float alpha)
    {
        foreach (SpriteRenderer r in allSprites())
        {
            Color c = r.color;
            c.a = alpha;
            r.color = c;
        }
    }

    IEnumerable<SpriteRenderer> allSprites()
    {
        if (body != null) yield return body;
        if (extraSprites == null) yield break;
        foreach (SpriteRenderer r in extraSprites)
            if (r != null) yield return r;
    }

    void setCollidersEnabled(bool on)
    {
        foreach (Collider2D col in ownColliders)
            if (col != null) col.enabled = on;
    }
}
