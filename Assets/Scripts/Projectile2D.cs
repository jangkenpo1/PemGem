using UnityEngine;

public class Projectile2D : MonoBehaviour
{
    public bool isPlayerProjectile = true;
    public int damage = 2;
    public float speed = 10f;
    public float lifetime = 3.5f;

    private Vector2 direction = Vector2.right;
    private bool launched = false;
    private Rigidbody2D rb;

    public void Launch(Vector2 dir, float moveSpeed, int dmg, bool fromPlayer, Sprite sprite, Color tint, float scale = 1f)
    {
        direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        speed = moveSpeed;
        damage = dmg;
        isPlayerProjectile = fromPlayer;
        launched = true;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingOrder = 6;

        transform.localScale = Vector3.one * scale;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.28f;

        // Dynamic + gravityScale=0 + Continuous menjamin OnTriggerEnter2D selalu terpanggil
        // terhadap Static (Tilemap), Kinematic (Boss), maupun Dynamic (Player)!
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = direction * speed;

        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (!launched || rb == null) return;
        rb.linearVelocity = direction * speed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!launched || other == null) return;

        if (isPlayerProjectile)
        {
            BossHealth boss = other.GetComponentInParent<BossHealth>();
            if (boss != null)
            {
                boss.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage, transform);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            if (other.CompareTag("Player"))
            {
                PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
                if (ph != null)
                {
                    ph.TakeDamage(damage, transform.position);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // Hancur jika menabrak dinding solid (non-trigger, bukan karakter)
        if (!other.isTrigger && !other.CompareTag("Player") && other.GetComponentInParent<BossHealth>() == null && other.GetComponentInParent<EnemyHealth>() == null)
        {
            Destroy(gameObject);
        }
    }
}
