using UnityEngine;

// arrow, dotted line and an X that show where the spell will go while right click is held
public class spellAim : MonoBehaviour
{
    public SpriteRenderer arrow;
    public SpriteRenderer target;
    public Material dotMaterial;
    public float arrowDistance = 0.2f;
    public float arrowLength = 0.24f;
    public float opacity = 0.6f;
    public float pulseSpeed = 4f;

    LineRenderer dots;

    void Awake()
    {
        dots = gameObject.AddComponent<LineRenderer>();
        dots.material = dotMaterial;
        dots.textureMode = LineTextureMode.Tile;
        dots.textureScale = new Vector2(12.5f, 1f);
        dots.widthMultiplier = 0.02f;
        dots.positionCount = 2;
        dots.sortingOrder = 4;
        hide();
    }

    public void show(Transform caster, spell_SO spell)
    {
        Vector2 start = caster.position;
        Vector2 direction = caster.right;
        float distance = getRange(spell);

        // find the first wall or enemy, the player and other spells don't block it
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(start, direction, distance))
        {
            if (hit.collider.isTrigger) continue;
            if (hit.collider.transform.root == caster.root) continue;
            if (hit.collider.GetComponent<SpellSystem>() != null) continue;
            distance = hit.distance;
            break;
        }
        Vector2 end = start + direction * distance;

        // the spell's colour, or grey if there isn't enough mana
        Color color = spell.debuffTint;
        if (Mana_System.Instance.Mana < spell.manaCost) color = Color.gray;
        color.a = opacity;

        // the arrow sits a bit in front of the player and fades in and out
        arrow.transform.localPosition = new Vector3(arrowDistance + arrowLength / 2f, 0f, 0f);
        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;
        arrow.color = new Color(color.r, color.g, color.b, opacity * (0.3f + 0.7f * pulse));
        arrow.enabled = true;

        float dotsStart = arrowDistance + arrowLength;
        dots.enabled = distance > dotsStart;
        dots.SetPosition(0, start + direction * dotsStart);
        dots.SetPosition(1, end);
        dots.startColor = color;
        dots.endColor = color;

        target.transform.position = end;
        target.transform.rotation = Quaternion.identity;
        target.color = color;
        target.enabled = true;
    }

    public void hide()
    {
        arrow.enabled = false;
        target.enabled = false;
        dots.enabled = false;
    }

    float getRange(spell_SO spell)
    {
        SpellSystem spellSystem = spell.spellPrefab.GetComponent<SpellSystem>();
        if (spellSystem.limit_Type == SpellSystem.LimitType.Range) return spellSystem.rangeIfRange;
        return spellSystem.speedIfProjectile * spellSystem.timeIfTimer;
    }
}
