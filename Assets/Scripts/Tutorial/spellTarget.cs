using UnityEngine;

// a target for the spell lesson, it only counts when the player is standing behind the line
public class spellTarget : MonoBehaviour
{
    public Transform spellLine;
    public SpriteRenderer targetSprite;
    public Color hitColor = Color.green;

    enemyBase enemy;
    Transform playerTransform;
    int fullHealth;
    bool done;

    void Start()
    {
        enemy = GetComponent<enemyBase>();
        fullHealth = enemy.health;
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        if (enemy.health >= fullHealth) return;
        enemy.health = fullHealth;

        // the hallway goes left to right, so behind the line means a smaller x
        bool behindLine = playerTransform.position.x <= spellLine.position.x;
        if (behindLine && !done)
        {
            done = true;
            targetSprite.color = hitColor;
            tutorialManager.Instance.targetHit();
        }
    }

    // spell debuffs put the old colour back when they wear off, so keep it green
    void LateUpdate()
    {
        if (done) targetSprite.color = hitColor;
    }
}
