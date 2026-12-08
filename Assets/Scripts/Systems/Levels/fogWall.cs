using UnityEngine;

// fog that blocks the player when it is solid
public class fogWall : MonoBehaviour
{
    public SpriteRenderer band;
    public ParticleSystem puffs;
    public Collider2D blocker;
    public float fadeTime = 1f;

    bool clearing;

    public void setSolid(bool solid)
    {
        blocker.enabled = solid;
    }

    public void clear()
    {
        clearing = true;
        blocker.enabled = false;
        puffs.Stop();
    }

    void Update()
    {
        if (!clearing) return;

        Color color = band.color;
        color.a = Mathf.MoveTowards(color.a, 0f, Time.deltaTime / fadeTime);
        band.color = color;
    }
}
