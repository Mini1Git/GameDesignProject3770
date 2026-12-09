using UnityEngine;
using UnityEngine.InputSystem;

public class SpellCasting : MonoBehaviour
{
    public void Cast(spell_SO spell)
    {
        if (spell == null) return;

        player owner = GetComponent<player>();
        Quaternion rotation = owner != null ? owner.AimRotation : transform.rotation;

        if (spell.positionType == PositionType.Mouse)
        {
            // Spawns at the mouse's world position, oriented toward where the player is facing
            Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
            mouseScreenPos.z = -Camera.main.transform.position.z;
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

            Instantiate(spell.spellPrefab, mouseWorldPos, rotation);
        }
        else if (spell.positionType == PositionType.Caster)
        {
            // Spawns at the player's position and fires in the direction the player is facing
            Instantiate(spell.spellPrefab, transform.position, rotation);
        }
    }
}
