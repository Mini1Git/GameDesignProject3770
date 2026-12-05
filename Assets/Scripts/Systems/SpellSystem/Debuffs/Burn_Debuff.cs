using System;
using UnityEngine;

public class Burn_Debuff : BaseDebuff
{
    

    /// <summary>
    /// Deals burn damage once per tick while the debuff is active.
    /// </summary>
    protected override void applyDebuff(spell_SO spell)
    {
        enemy.takeDmg(spell.debuffDamagePerTick); // swap in whatever your damage method is called
    }

    protected override void OnActivated(spell_SO spell)
    {   
        if (enemy == null)
        {
            Debug.Log("BOOM");
        }
        
    }
}