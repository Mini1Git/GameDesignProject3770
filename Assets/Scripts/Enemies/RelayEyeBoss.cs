using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class RelayEyeBoss : enemyBase
{
    enum Phase { Dormant, Laser, Shield, Grid }
    Phase phase;
    public Transform room;
    public float roomSize = 3.36f;
    public SpriteRenderer body;
    public Sprite standby;
    public BossVoiceLines voice;

    [Header("Sweep")]
    public SpriteRenderer beam;
    public SpriteRenderer core;
    public int laserDamage = 15;
    public float chargeTime = 1f;
    public float warningTime = .8f;
    [Min(.1f)] public float sweepTime = 3f;
    public float recovery = 2.5f;

    [Header("Shield")]
    public enemyBase drone;
    public Transform[] spawnPoints;
    public GameObject shield;
    public SpriteRenderer[] segments;
    readonly List<enemyBase> alive = new();

    [Header("Floor")]
    public SpriteRenderer[] cells;
    public int gridDamage = 18;
    [Min(.1f)] public float gridWarning = 1.6f;
    public float gridActive = .8f;
    public float gridRest = .8f;

    player target;
    RelayEyeEncounter arena;
    int Half => maxHealth / 2;

    public void Begin(player entrant, RelayEyeEncounter encounter)
    {
        target = entrant;
        arena = encounter;
        phase = Phase.Laser;
        voice.Progress(health, maxHealth, voice.phaseOne);
        StartCoroutine(Sweeps());
    }

    public override bool takeDmg(int dmg)
    {
        if (phase == Phase.Dormant || phase == Phase.Shield) return false;
        if (phase == Phase.Laser) dmg = Mathf.Min(dmg, health - Half);
        if (!base.takeDmg(dmg)) return false;

        if (health <= 0)
        {
            voice.Progress(0, maxHealth);
            HideAttacks();
            // The arena owns the persistent shell and voice. Stop the normal shrinking animation.
            gameObject.SetActive(false);
        }
        else if (phase == Phase.Laser && health == Half)
        {
            phase = Phase.Shield;
            arena.PlayMusicAfterVoice(arena.phaseTwoMusic);
            StopAllCoroutines();
            HideAttacks();
            voice.Progress(health, maxHealth, voice.phaseTwo);
            StartCoroutine(ShieldPhase());
        }
        else voice.Progress(health, maxHealth);
        return true;
    }

    void HideAttacks()
    {
        beam.enabled = core.enabled = false;
        foreach (var cell in cells) cell.enabled = false;
    }

    IEnumerator Sweeps()
    {
        int side = 1;
        while (true)
        {
            for (float t = 0; t < chargeTime; t += Time.deltaTime)
            {
                body.color = Color.Lerp(Color.white, new Color(1f, .48f, .4f), t / chargeTime);
                yield return null;
            }
            DrawBeam(-90 - side * 70, false);
            yield return new WaitForSeconds(warningTime);
            for (float t = 0; t < sweepTime; t += Time.deltaTime)
            {
                DrawBeam(-90 + side * Mathf.Lerp(-70, 70, t / sweepTime), true);
                yield return null;
            }
            HideAttacks();
            body.color = Color.white;
            side = -side;
            yield return new WaitForSeconds(recovery);
        }
    }

    void DrawBeam(float angle, bool hot)
    {
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        Vector2 dir = rotation * Vector3.right;
        Vector2 origin = transform.position;
        Vector2 offset = origin - (Vector2)room.position;
        float half = roomSize * .5f;
        float length = Mathf.Min((half - Mathf.Sign(dir.x) * offset.x) / Mathf.Max(.0001f, Mathf.Abs(dir.x)),
                                 (half + offset.y) / -dir.y);
        beam.enabled = true;
        core.enabled = hot;
        beam.transform.SetPositionAndRotation(origin + dir * (length * .5f), rotation);
        beam.transform.localScale = new Vector3(length, hot ? .085f : .018f, 1);
        Vector2 delta = (Vector2)target.transform.position - origin;
        Vector2 nearest = dir * Mathf.Clamp(Vector2.Dot(dir, delta), 0, length);
        if (hot && Time.deltaTime > 0 && (delta - nearest).sqrMagnitude < .12f * .12f)
            target.takeDmg(laserDamage, transform);
    }

    IEnumerator ShieldPhase()
    {
        var online = body.sprite;
        body.color = Color.white;
        body.sprite = standby;
        shield.SetActive(true);
        yield return new WaitForSeconds(.7f);
        int remaining = segments.Length;
        const int firstWave = 3;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var bot = Instantiate(drone, spawnPoints[i].position, Quaternion.identity);
            bot.suppressRewards = true;
            bot.aggroRange = roomSize * 2;
            bot.forceAggro();
            alive.Add(bot);

            if (i + 1 != firstWave && i + 1 != spawnPoints.Length) continue;
            while (alive.Count > 0)
            {
                int killed = alive.RemoveAll(unit => unit == null || unit.health <= 0);
                for (int j = 0; j < killed; j++) segments[--remaining].enabled = false;
                yield return null;
            }
            if (i + 1 == firstWave) yield return new WaitForSeconds(1.5f);
        }
        yield return new WaitForSeconds(.4f);
        shield.SetActive(false);
        body.sprite = online;
        phase = Phase.Grid;
        arena.PlayMusicAfterVoice(arena.phaseThreeMusic);
        voice.Progress(health, maxHealth, voice.phaseThree);
        yield return GridPhase();

    }

    IEnumerator GridPhase()
    {
        for (int parity = 0; ; parity = 1 - parity)
        {
            for (int i = parity; i < 9; i += 2) cells[i].enabled = true;
            for (float t = 0; t < gridWarning; t += Time.deltaTime)
            {
                Color tint = Color.Lerp(new Color(1, 1, 1, .35f), new Color(1, .2f, .15f, .55f),
                    Mathf.InverseLerp(gridWarning * .25f, gridWarning, t));
                for (int i = parity; i < 9; i += 2) cells[i].color = tint;
                yield return null;
            }
            for (int i = parity; i < 9; i += 2) cells[i].color = new Color(1, 0, 0, .8f);
            for (float t = 0; t < gridActive; t += Time.deltaTime)
            {
                Vector2 pos = (target.transform.position - room.position) / roomSize;
                int x = Mathf.FloorToInt((pos.x + .5f) * 3);
                int y = Mathf.FloorToInt((.5f - pos.y) * 3);
                if (Time.deltaTime > 0 && x >= 0 && x < 3 && y >= 0 && y < 3 && (x + y) % 2 == parity)
                    target.takeDmg(gridDamage, transform);
                yield return null;
            }
            HideAttacks();
            yield return new WaitForSeconds(gridRest);
        }
    }
}
