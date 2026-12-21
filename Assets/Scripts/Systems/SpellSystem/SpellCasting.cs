using UnityEngine;
using UnityEngine.InputSystem;

public class SpellCasting : MonoBehaviour
{
    public void Cast(spell_SO spell)
    {
        if (spell == null) return;

        player owner = GetComponent<player>();
        Quaternion rotation = owner != null ? owner.AimRotation : transform.rotation;
        Vector3 origin = transform.position;

        if (spell.positionType == PositionType.Mouse)
        {
            // Spawns at the mouse's world position, oriented toward where the player is facing
            Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
            mouseScreenPos.z = -Camera.main.transform.position.z;
            origin = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        }

        // Bind the cast before Start, even if the player immediately cycles spells.
        GameObject instance = Instantiate(spell.spellPrefab, origin, rotation);
        if (instance.TryGetComponent(out SpellSystem projectile)) projectile.spellData = spell;
    }
}
