using UnityEngine;

// The trigger surrounds the solid door. Keep the passage clear once the player enters.
public sealed class LabDoor : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<player>() != null)
            gameObject.SetActive(false);
    }
}
