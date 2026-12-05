using System.Collections;
using UnityEngine;

public class AbyssalSlamZone : MonoBehaviour
{
    public float warningDuration = 0.85f;
    public float damageRadius = 1.2f;
    public int damage = 2;

    private SpriteRenderer sr;

    public void Initialize(Sprite warningSprite, float radius, int dmg, float delay = 0.85f)
    {
        damageRadius = radius;
        damage = dmg;
        warningDuration = delay;

        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = warningSprite;
        sr.sortingOrder = 2;

        float scale = damageRadius * 1.15f;
        transform.localScale = Vector3.one * scale;

        StartCoroutine(SlamRoutine());
    }

    private IEnumerator SlamRoutine()
    {
        float t = 0f;
        while (t < warningDuration)
        {
            t += Time.deltaTime;
            float pulse = 0.55f + 0.45f * Mathf.Sin(t * 22f);
            if (sr != null) sr.color = new Color(1f, 0.25f, 0.35f, pulse);
            yield return null;
        }

        // Ledakan!
        if (sr != null)
        {
            sr.color = new Color(1f, 0.92f, 0.72f, 1f);
            transform.localScale *= 1.25f;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, damageRadius);
        foreach (Collider2D col in hits)
        {
            if (col != null && col.CompareTag("Player"))
            {
                PlayerHealth ph = col.GetComponentInParent<PlayerHealth>();
                if (ph != null)
                {
                    ph.TakeDamage(damage, transform.position);
                    break;
                }
            }
        }

        yield return new WaitForSeconds(0.18f);
        Destroy(gameObject);
    }
}
