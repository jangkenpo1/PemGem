using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("Serangan Pedang (Klik Kiri)")]
    public int meleeDamage = 2;
    public float attackRange = 1.05f;
    public float attackOffset = 0.65f;
    public LayerMask enemyLayers;

    [Header("Skill Blessing 1: Blink Dash (Spasi)")]
    public float dashSpeed = 14f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1.0f;

    [Header("Skill Blessing 2: Holy Wave (Klik Kanan / Q)")]
    public Sprite holyWaveSprite;
    public int holyWaveDamage = 2;
    public float holyWaveSpeed = 11f;
    public float holyWaveCooldown = 2.2f;

    [Header("Skill Blessing 3: Blessing Heal (F)")]
    public int healAmount = 3;
    public float healCooldown = 9.0f;

    public float DashCooldownRemaining => Mathf.Max(0f, nextDashTime - Time.time);
    public float WaveCooldownRemaining => Mathf.Max(0f, nextWaveTime - Time.time);
    public float HealCooldownRemaining => Mathf.Max(0f, nextHealTime - Time.time);

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private PlayerHealth playerHealth;

    private Vector2 movement;
    private Vector2 lastFaceDir = new Vector2(0, -1);

    private InputAction moveAction;
    private InputAction attackAction;

    private bool isAttacking = false;
    private bool isDashing = false;
    private Vector2 dashDir = Vector2.down;
    private float nextDashTime = 0f;
    private float nextWaveTime = 0f;
    private float nextHealTime = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerHealth = GetComponent<PlayerHealth>();

        moveAction = new InputAction("Move");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");

        attackAction = new InputAction("Attack", binding: "<Mouse>/leftButton");
    }

    void OnEnable() { moveAction.Enable(); attackAction.Enable(); }
    void OnDisable() { moveAction.Disable(); attackAction.Disable(); }

    public bool HasBlessingPowers()
    {
        if (StoryManager.HasBlessing) return true;
        return SceneManager.GetActiveScene().name == "Castle";
    }

    void Update()
    {
        if (playerHealth != null && playerHealth.isDead)
        {
            movement = Vector2.zero;
            if (anim != null) anim.SetFloat("Speed", 0f);
            return;
        }

        // Kunci gerak dan serangan saat dialog, intro pending, atau buku petunjuk sedang terbuka
        bool uiBlocked = (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive)
            || (StoryManager.Instance != null && StoryManager.Instance.IsIntroPending)
            || GuidebookUI.IsOpen;
        if (uiBlocked)
        {
            movement = Vector2.zero;
            if (anim != null) anim.SetFloat("Speed", 0f);
            return;
        }

        movement = moveAction.ReadValue<Vector2>();

        if (!isAttacking && !isDashing)
        {
            if (movement.sqrMagnitude > 0.001f)
            {
                lastFaceDir = movement.normalized;
                if (anim != null)
                {
                    anim.SetFloat("MoveX", Mathf.Abs(movement.x));
                    anim.SetFloat("MoveY", movement.y);
                }
                if (movement.x < -0.01f) transform.localScale = new Vector3(-1, 1, 1);
                else if (movement.x > 0.01f) transform.localScale = new Vector3(1, 1, 1);
            }
            if (anim != null) anim.SetFloat("Speed", movement.sqrMagnitude);
        }

        if (!HasBlessingPowers()) return;

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // 1. Serangan Pedang Melee (Klik Kiri, abaikan klik di atas UI)
        if (!pointerOverUI && attackAction.WasPressedThisFrame() && !isAttacking && !isDashing)
        {
            isAttacking = true;
            if (anim != null)
            {
                anim.SetFloat("Speed", 0f);
                anim.SetTrigger("Attack");
            }
            Invoke(nameof(SerangMusuh), 0.16f);
            Invoke(nameof(SelesaiSerang), 0.42f);
        }

        // 2. Blink Dash (Spasi)
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && !isDashing && Time.time >= nextDashTime)
        {
            Vector2 dir = movement.sqrMagnitude > 0.01f ? movement.normalized : lastFaceDir;
            StartCoroutine(DashRoutine(dir));
        }

        // 3. Holy Wave (Klik Kanan di luar UI atau Q)
        bool wavePressed = (!pointerOverUI && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            || (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
        if (wavePressed && !isAttacking && !isDashing && Time.time >= nextWaveTime)
        {
            FireHolyWave();
        }

        // 4. Blessing Heal (F)
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && Time.time >= nextHealTime)
        {
            if (playerHealth != null && playerHealth.Heal(healAmount))
            {
                nextHealTime = Time.time + healCooldown;
            }
        }
    }

    private IEnumerator DashRoutine(Vector2 dir)
    {
        isDashing = true;
        isAttacking = false;
        CancelInvoke(nameof(SerangMusuh));
        CancelInvoke(nameof(SelesaiSerang));

        dashDir = dir.normalized;
        lastFaceDir = dashDir;
        nextDashTime = Time.time + dashCooldown;

        if (playerHealth != null) playerHealth.isDashInvulnerable = true;
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.55f, 0.92f, 1f, 0.85f);

        yield return new WaitForSeconds(dashDuration);

        if (playerHealth != null) playerHealth.isDashInvulnerable = false;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        isDashing = false;
    }

    private void FireHolyWave()
    {
        nextWaveTime = Time.time + holyWaveCooldown;
        isAttacking = true;
        if (anim != null)
        {
            anim.SetFloat("Speed", 0f);
            anim.SetTrigger("Attack");
        }

        GameObject projGo = new GameObject("HolyWave");
        projGo.transform.position = (Vector2)transform.position + lastFaceDir * 0.55f;
        Projectile2D proj = projGo.AddComponent<Projectile2D>();
        proj.Launch(lastFaceDir, holyWaveSpeed, holyWaveDamage, true, holyWaveSprite, Color.white, 1.15f);

        Invoke(nameof(SelesaiSerang), 0.28f);
    }

    void SerangMusuh()
    {
        if (playerHealth != null && playerHealth.isDead) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive) return;
        if (GuidebookUI.IsOpen) return;

        Vector2 attackPos = rb.position + lastFaceDir * attackOffset;
        Collider2D[] hitTargets = Physics2D.OverlapCircleAll(attackPos, attackRange);

        var hitBosses = new System.Collections.Generic.HashSet<BossHealth>();
        var hitEnemies = new System.Collections.Generic.HashSet<EnemyHealth>();

        foreach (Collider2D col in hitTargets)
        {
            if (col == null || col.CompareTag("Player")) continue;

            BossHealth boss = col.GetComponentInParent<BossHealth>();
            if (boss != null && hitBosses.Add(boss))
            {
                boss.TakeDamage(meleeDamage);
            }

            EnemyHealth health = col.GetComponentInParent<EnemyHealth>();
            if (health != null && hitEnemies.Add(health))
            {
                health.TakeDamage(meleeDamage, transform);
            }
        }
    }

    void SelesaiSerang()
    {
        isAttacking = false;
    }

    void FixedUpdate()
    {
        if (playerHealth != null && playerHealth.isDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (playerHealth != null && playerHealth.isKnockedBack)
        {
            return;
        }

        rb.linearVelocity = Vector2.zero;

        if (isDashing)
        {
            rb.MovePosition(rb.position + dashDir * dashSpeed * Time.fixedDeltaTime);
            return;
        }

        if (!isAttacking && movement.sqrMagnitude > 0.001f)
        {
            rb.MovePosition(rb.position + movement.normalized * moveSpeed * Time.fixedDeltaTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector2 faceDir = lastFaceDir == Vector2.zero ? new Vector2(0, -1) : lastFaceDir;
        Vector2 attackPos = (Vector2)transform.position + faceDir * attackOffset;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPos, attackRange);
    }
}
