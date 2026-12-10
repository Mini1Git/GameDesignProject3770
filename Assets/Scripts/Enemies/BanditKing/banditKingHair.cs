using UnityEngine;

// Bandit King hair: loops a SpriteRenderer through a list of sprites (hair1, hair2, hair3).
// Drop the frames into the Frames list in the Inspector (the art hookup does this for you).
// With no frames it does nothing, so it's safe to leave on before the art exists.

[RequireComponent(typeof(SpriteRenderer))]
public class banditKingHair : MonoBehaviour
{
    public Sprite[] frames;
    [Min(0f)] public float framesPerSecond = 6f;
    [Tooltip("Plays 1-2-3-2-1 instead of 1-2-3-1-2-3, which looks smoother for hair blowing")]
    public bool pingPong = true;
    [Tooltip("Start on a random frame so several copies don't move in sync")]
    public bool randomStart = true;

    private SpriteRenderer sr;
    private float timer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (randomStart) timer = Random.Range(0f, 10f);
        showFrame();
    }

    void Update()
    {
        timer += Time.deltaTime;
        showFrame();
    }

    void showFrame()
    {
        if (frames == null || frames.Length == 0 || framesPerSecond <= 0f) return;
        int n = frames.Length;
        int step = (int)(timer * framesPerSecond);
        int index;
        if (pingPong && n > 2)
        {
            int cycle = 2 * n - 2;
            int k = step % cycle;
            index = k < n ? k : cycle - k;
        }
        else
        {
            index = step % n;
        }
        if (frames[index] != null) sr.sprite = frames[index];
    }
}
