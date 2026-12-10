using UnityEngine;

public class projectile : MonoBehaviour
{
    public float speed = 5f;
    public int damage = 1;
    [SerializeField, Min(0f)] private float lifetime;
    private Collider2D myCollider;

    void Start()
    {
        myCollider = GetComponent<Collider2D>();
        if (lifetime > 0f) Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Translate(Vector3.right * speed * Time.deltaTime);
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (lifetime > 0f && (collision.isTrigger || collision.GetComponentInParent<enemyBase>() != null)) return;
        Debug.Log("Something entered: " + collision);
        if (collision.gameObject.tag == "Player")
        {
            collision.GetComponent<player>().takeDmg(damage, transform);
        }
        if (collision.gameObject.tag != "Enemy")
        {
            Destroy(gameObject);
        }

    }
}
