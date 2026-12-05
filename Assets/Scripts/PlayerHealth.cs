using System;
using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 10;
    public int currentHealth { get; private set; }
    public float invulnerabilityDuration = 0.8f;

    public bool isDead { get; private set; }
    public bool isDashInvulnerable { get; set; }
    public bool isKnockedBack { get; private set; }

    public event Action<int, int> OnHealthChanged;
    public event Action OnPlayerDied;

    private bool isHitInvulnerable = false;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Color originalColor = Color.white;

    private void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int damage, Vector2 sourcePosition)
    {
        if (isDead || isHitInvulnerable || isDashInvulnerable) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive) return;
        if (StoryManager.Instance != null && StoryManager.Instance.currentStage == StoryStage.Victory) return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(HitFlashRoutine(sourcePosition));
        }
    }

    public bool Heal(int amount)
    {
        if (isDead || currentHealth >= maxHealth) return false;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        StartCoroutine(HealFlashRoutine());
        return true;
    }

    private IEnumerator HitFlashRoutine(Vector2 sourcePosition)
    {
        isHitInvulnerable = true;

        // Knockback singkat & terkontrol lalu hentikan velocity supaya tidak meluncur liar
        if (rb != null)
        {
            isKnockedBack = true;
            Vector2 dir = ((Vector2)transform.position - sourcePosition);
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            rb.linearVelocity = dir * 5.5f;
        }

        float elapsed = 0f;
        bool toggle = false;
        while (elapsed < invulnerabilityDuration)
        {
            if (isKnockedBack && elapsed >= 0.12f)
            {
                isKnockedBack = false;
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }

            toggle = !toggle;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = toggle ? new Color(1f, 0.35f, 0.35f, 1f) : new Color(1f, 1f, 1f, 0.55f);
            }
            yield return new WaitForSeconds(0.06f);
            elapsed += 0.06f;
        }

        isKnockedBack = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
        isHitInvulnerable = false;
    }

    private IEnumerator HealFlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(0.55f, 1f, 0.72f, 1f);
        yield return new WaitForSeconds(0.28f);
        if (!isHitInvulnerable && !isDashInvulnerable)
            spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        isDead = true;
        isKnockedBack = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.5f, 0.25f, 0.25f, 0.85f);

        OnPlayerDied?.Invoke();
        if (PlayerHUD.Instance != null)
        {
            PlayerHUD.Instance.ShowDefeatScreen();
        }
    }
}
