using UnityEngine;

// keeps effects like fireflies around the player without turning with them
public class followPlayer : MonoBehaviour
{
    Transform player;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void LateUpdate()
    {
        transform.position = player.position;
    }
}
