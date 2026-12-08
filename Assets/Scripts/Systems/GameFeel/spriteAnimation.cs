using UnityEngine;

// plays a list of sprites over and over
public class spriteAnimation : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;

    SpriteRenderer spriteRenderer;
    float timer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (frames.Length == 0) return;
        timer += Time.deltaTime;
        spriteRenderer.sprite = frames[(int)(timer * fps) % frames.Length];
    }
}
