using UnityEngine;

// a training dummy that heals itself and tells the tutorial when it gets hit
public class trainingDummy : MonoBehaviour
{
    public bool canBreak;

    enemyBase enemy;
    PlayerMeleeAttack playerAttack;
    int fullHealth;

    void Start()
    {
        enemy = GetComponent<enemyBase>();
        fullHealth = enemy.health;
        playerAttack = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMeleeAttack>();
    }

    void Update()
    {
        // once it can break it takes damage like a normal enemy and drops its xp when it dies
        if (canBreak) return;

        // enemyBase lowers its health when hit, so lower health means we just got hit
        if (enemy.health < fullHealth)
        {
            enemy.health = fullHealth;
            tutorialManager.Instance.dummyHit(playerAttack.LastAttackWasHeavy);
        }
    }
}
