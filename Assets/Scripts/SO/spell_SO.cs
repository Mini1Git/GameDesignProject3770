using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;



[CreateAssetMenu(fileName = "spell_SO", menuName = "Spells/spell_SO")]
public class spell_SO : itemData
{
    
    public GameObject spellPrefab;
    [Tooltip("Point on the inventory icon held in the palm, from bottom left (0,0) to top right (1,1).")]
    public Vector2 gripPoint = new Vector2(0.25f, 0.5f);
    [TextArea(2,10)]
    public string spellDescription;

    [Header("Spell Type Settings")]
    public PositionType positionType;
    public ElementType elementType;
    //debuff settings
    [Header("Slow Debuff Settings")]
    [Range(0.05f, 1f)] public float slowMultiplier = 0.5f; // 0.5 = half speed

    [Header("Spell Settings")]
    public bool tickEffect = true;
    public int damage = 1;
    public float manaCost = 1;
    public float knockbackMultiplier = 10; // distance = (damage / enemy max health) * this
    public float knockbackMaxDistance = 1;
    [Header("Per Tick Settings")]
    public int debuffDamagePerTick = 1; // put to 0 if it's not a damaging debuff.

    [Header("Debuff Visuals")]
    public Color debuffTint;
    public GameObject debuffEffectPrefab;
    
    [Header("Debuff Timing")]
    public float debuffDuration = 5f;
    public float tickInterval = 1;

    

    // spells always count as spell items so they only go in spell slots
    private void Reset()
    {
        type = itemType.spell;
    }
}
