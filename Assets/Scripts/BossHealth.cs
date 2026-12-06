using System.Collections;
using UnityEngine;

public class BossHealth : MonoBehaviour
{
    public string bossDisplayName = "RAJA IBLIS MALAKOR";
    public int maxHealth = 45;
    public int currentHealth { get; private set; }
    public bool isDead { get; private set; }
    public bool isPhaseTwo { get; private set; }

    [Header("Dialog Kemenangan Setelah Boss Kalah")]
    public DialogueLine[] victoryLines;

    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private DemonKingBoss bossAI;
    private ZerathulAnimation zer;
    private Color baseTint = Color.white;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        bossAI = GetComponent<DemonKingBoss>();
        zer = GetComponent<ZerathulAnimation>();
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;
        if (bossAI != null && !bossAI.isBattleActive) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (PlayerHUD.Instance != null)
        {
            PlayerHUD.Instance.UpdateBossHP(currentHealth, maxHealth);
        }

        if (!isPhaseTwo && currentHealth > 0 && currentHealth <= maxHealth / 2)
        {
            EnterPhaseTwo();
        }

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HitFlashRoutine());
        }
    }

    private void EnterPhaseTwo()
    {
        isPhaseTwo = true;
        baseTint = new Color(1f, 0.72f, 0.72f, 1f);
        if (spriteRenderer != null) spriteRenderer.color = baseTint;

        if (PlayerHUD.Instance != null)
        {
            PlayerHUD.Instance.ShowToast("FASE 2 — RAJA IBLIS MALAKOR MENGAMUK!", 3.0f);
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.3f, 0.3f, 1f);
        yield return new WaitForSeconds(0.1f);
        if (spriteRenderer != null && !isDead) spriteRenderer.color = baseTint;
        flashCoroutine = null;
    }

    private void Die()
    {
        isDead = true;
        if (bossAI != null) bossAI.StopBattle();

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        if (zer != null)
        {
            zer.Die();
        }
        else if (anim != null)
        {
            anim.SetBool("IsMoving", false);
            anim.SetTrigger("Die");
        }

        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.SetStage(StoryStage.Victory);
        }

        // Bersihkan semua bola api & zona ledakan tersisa agar Raka tidak terkena hit setelah Boss kalah
        foreach (Projectile2D proj in FindObjectsByType<Projectile2D>(FindObjectsSortMode.None))
        {
            if (proj != null && !proj.isPlayerProjectile) Destroy(proj.gameObject);
        }
        foreach (AbyssalSlamZone zone in FindObjectsByType<AbyssalSlamZone>(FindObjectsSortMode.None))
        {
            if (zone != null) Destroy(zone.gameObject);
        }

        StartCoroutine(VictorySequenceRoutine());
    }

    private IEnumerator VictorySequenceRoutine()
    {
        yield return new WaitForSeconds(1.35f);

        if (victoryLines != null && victoryLines.Length > 0 && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartDialogue(victoryLines, () =>
            {
                if (PlayerHUD.Instance != null) PlayerHUD.Instance.ShowVictoryScreen();
            });
        }
        else
        {
            if (PlayerHUD.Instance != null) PlayerHUD.Instance.ShowVictoryScreen();
        }
    }
}
