using UnityEngine;

public class Poison_Debuff : BaseDebuff
{
    /// <summary>
    /// Poison Debuff functions similar to Burn.
    /// </summary>
    /// <param name="spell"></param>
    protected override void applyDebuff(spell_SO spell)
    {
        enemy.takeDmg(spell.debuffDamagePerTick); // swap in whatever your damage method is called
    }
}
