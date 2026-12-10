using UnityEngine;

[System.Serializable]
public class MonkeyStrike
{
    [Min(1)] public int damage = 10;
    [Min(0.01f)] public float reach = 0.32f;
    [Range(1, 180)] public float arc = 70f;
    [Min(0.01f)] public float windup = 0.3f;
    [Min(0.01f)] public float swing = 0.14f;
    [Min(0.01f)] public float recovery = 0.45f;
}

[CreateAssetMenu(menuName = "Enemies/Monkey Boss Weapon")]
public class MonkeyBossWeapon : ScriptableObject
{
    public Sprite sprite;
    [Tooltip("Handle position in sprite units, relative to the imported sprite pivot.")]
    public Vector2 gripOffset;
    public MonkeyStrike strike = new MonkeyStrike();
}
