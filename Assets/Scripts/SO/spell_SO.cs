using UnityEngine;
using UnityEngine.UI;



[CreateAssetMenu(fileName = "spell_SO", menuName = "Scriptable Objects/spell_SO")]
public class spell_SO : itemData
{
    
    public GameObject spellPrefab;
    [TextArea(2,10)]
    public string spellDescription;

    [Header("Spell Type Settings")]
    public ElementType elementType;
    public PositionType positionType;
    [Header("Spell Settings")]
    public int damage;
    public float manaCost;
    [Header("Build up Setting")]
    public float buildUpIncrement = 1;
    [Header("Per Tick Settings")]
    public int debuffDamagePerTick;
    public int buildUpDecayPerSecond = 5;

    [Header("Debuff Visuals")]
    public GameObject debuffEffectPrefab;

    [Header("Buildup Particles")]
    public GameObject buildUpParticlePrefab;
    public float buildUpMaxEmissionRate = 20f;
    // spells always count as spell items so they only go in spell slots
    private void Reset()
    {
        type = itemType.spell;
    }
}
