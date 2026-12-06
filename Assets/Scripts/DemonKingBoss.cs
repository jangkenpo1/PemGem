using System.Collections;
using UnityEngine;

public class DemonKingBoss : MonoBehaviour
{
    [Header("Stat Pergerakan & Jarak")]
    public float phase1MoveSpeed = 2.35f;
    public float phase2MoveSpeed = 3.25f;
    public float cleaveRange = 2.75f;
    public float cleaveHitRadius = 2.15f;
    public int cleaveDamage = 2;

    [Header("Batas Arena (Agar Boss Tetap Di Dalam Ruang Singgasana)")]
    public Vector2 arenaMin = new Vector2(-7.2f, 11.2f);
    public Vector2 arenaMax = new Vector2(7.2f, 22.2f);

    [Header("Aset VFX Serangan Boss")]
    public Sprite hellfireOrbSprite;
    public Sprite abyssalWarningSprite;

    public bool isBattleActive { get; private set; } = false;

    private Transform player;
    private Animator anim;
    private SpriteRenderer sr;
    private BossHealth health;
    private Rigidbody2D rb;
    private ZerathulAnimation zer;

    private bool isPerformingAction = false;
    private float nextSpecialTime = 0f;
    private float nextCleaveTime = 0f;
    private int specialCycle = 0;
    private bool shouldChase = false;
    private Vector2 chaseTarget;
    private float currentMoveSpeed = 2.35f;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<BossHealth>();
        rb = GetComponent<Rigidbody2D>();
        zer = GetComponent<ZerathulAnimation>();
        if (zer != null)
        {
            zer.testKeys = false;
            ZerathulAI ai = GetComponent<ZerathulAI>();
            if (ai != null) ai.enabled = false;
        }
        if (rb != null)
        {
            rb.useFullKinematicContacts = true;
            rb.freezeRotation = true;
        }
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    public void StartBattle()
    {
        if (isBattleActive) return;
        isBattleActive = true;
        nextSpecialTime = Time.time + 2.2f;
        nextCleaveTime = Time.time + 0.8f;

        if (PlayerHUD.Instance != null && health != null)
        {
            PlayerHUD.Instance.ShowBossBar(health.bossDisplayName, health.currentHealth, health.maxHealth);
        }
    }

    public void StopBattle()
    {
        isBattleActive = false;
        isPerformingAction = false;
        shouldChase = false;
        StopAllCoroutines();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (anim != null) SetMoving(false);
    }

    private void Update()
    {
        shouldChase = false;

        if (!isBattleActive || (health != null && health.isDead)) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive)
        {
            if (anim != null) SetMoving(false);
            return;
        }
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }

        PlayerHealth ph = player.GetComponent<PlayerHealth>();
        if (ph != null && ph.isDead)
        {
            if (anim != null) SetMoving(false);
            return;
        }

        if (isPerformingAction) return;

        // Arah hadap Boss
        float dx = player.position.x - transform.position.x;
        if (zer != null)
        {
            zer.Face(player.position - transform.position);
        }
        else if (Mathf.Abs(dx) > 0.15f)
        {
            float sx = Mathf.Abs(transform.localScale.x);
            transform.localScale = new Vector3(dx < 0 ? -sx : sx, transform.localScale.y, 1f);
        }

        float dist = Vector2.Distance(transform.position, player.position);
        bool p2 = health != null && health.isPhaseTwo;

        // 1. Cek Serangan Spesial (Hellfire Volley / Abyssal Slam)
        if (Time.time >= nextSpecialTime)
        {
            specialCycle++;
            if (p2 && specialCycle % 2 == 0)
            {
                StartCoroutine(AbyssalSlamRoutine());
            }
            else
            {
                StartCoroutine(HellfireVolleyRoutine(p2 ? 5 : 3));
            }
            nextSpecialTime = Time.time + (p2 ? 3.4f : 4.5f);
            return;
        }

        // 2. Cek Dark Cleave jika dekat
        if (dist <= cleaveRange && Time.time >= nextCleaveTime)
        {
            StartCoroutine(DarkCleaveRoutine());
            nextCleaveTime = Time.time + (p2 ? 1.55f : 2.1f);
            return;
        }

        // 3. Kejar Raka dengan langkah berat (dieksekusi di FixedUpdate agar mulus)
        if (dist > cleaveRange * 0.78f)
        {
            shouldChase = true;
            chaseTarget = player.position;
            currentMoveSpeed = p2 ? phase2MoveSpeed : phase1MoveSpeed;
            if (anim != null) SetMoving(true);
        }
        else
        {
            if (anim != null) SetMoving(false);
        }
    }

    private void FixedUpdate()
    {
        if (!shouldChase || !isBattleActive || isPerformingAction || (health != null && health.isDead)) return;

        Vector2 curPos = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 nextPos = Vector2.MoveTowards(curPos, chaseTarget, currentMoveSpeed * Time.fixedDeltaTime);
        nextPos.x = Mathf.Clamp(nextPos.x, arenaMin.x, arenaMax.x);
        nextPos.y = Mathf.Clamp(nextPos.y, arenaMin.y, arenaMax.y);

        if (rb != null) rb.MovePosition(nextPos);
        else transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
    }

    private IEnumerator DarkCleaveRoutine()
    {
        isPerformingAction = true;
        if (anim != null)
        {
            SetMoving(false);
            PlayAttack();
        }

        // Telegraph singkat sebelum tebasan mengenai pemain
        Color preCol = sr != null ? sr.color : Color.white;
        if (sr != null) sr.color = new Color(1f, 0.55f, 0.35f, 1f);
        yield return new WaitForSeconds(0.28f);
        if (sr != null) sr.color = preCol;

        if (!isBattleActive || (health != null && health.isDead))
        {
            isPerformingAction = false;
            yield break;
        }

        // Hitbox tebasan besar ke arah Raka
        Vector2 dirToPlayer = player != null ? ((Vector2)player.position - (Vector2)transform.position).normalized : Vector2.down;
        Vector2 cleaveCenter = (Vector2)transform.position + dirToPlayer * 1.15f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(cleaveCenter, cleaveHitRadius);
        foreach (Collider2D col in hits)
        {
            if (col != null && col.CompareTag("Player"))
            {
                PlayerHealth ph = col.GetComponentInParent<PlayerHealth>();
                if (ph != null)
                {
                    ph.TakeDamage(cleaveDamage, transform.position);
                    break;
                }
            }
        }

        yield return new WaitForSeconds(0.36f);
        isPerformingAction = false;
    }

    private IEnumerator HellfireVolleyRoutine(int orbCount)
    {
        isPerformingAction = true;
        if (anim != null)
        {
            SetMoving(false);
            PlayCast();
        }

        yield return new WaitForSeconds(0.32f);

        if (!isBattleActive || (health != null && health.isDead) || player == null)
        {
            isPerformingAction = false;
            yield break;
        }

        Vector2 baseDir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
        float spread = orbCount == 5 ? 18f : 20f;
        float startAngle = baseAngle - spread * (orbCount - 1) * 0.5f;

        for (int i = 0; i < orbCount; i++)
        {
            float ang = (startAngle + spread * i) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            SpawnHellfireOrb((Vector2)transform.position + dir * 0.9f, dir, 6.4f);
        }

        yield return new WaitForSeconds(0.45f);
        isPerformingAction = false;
    }

    private IEnumerator AbyssalSlamRoutine()
    {
        isPerformingAction = true;
        if (anim != null)
        {
            SetMoving(false);
            PlayCast();
        }

        yield return new WaitForSeconds(0.28f);

        if (!isBattleActive || (health != null && health.isDead) || player == null)
        {
            isPerformingAction = false;
            yield break;
        }

        // 3 Zona ledakan Abyssal di sekitar posisi Raka
        Vector2 target = player.position;
        Vector2[] offsets = new Vector2[]
        {
            Vector2.zero,
            new Vector2(2.3f, 0.8f),
            new Vector2(-2.3f, -0.8f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 pos = target + offsets[i];
            pos.x = Mathf.Clamp(pos.x, arenaMin.x, arenaMax.x);
            pos.y = Mathf.Clamp(pos.y, arenaMin.y, arenaMax.y);

            GameObject zGo = new GameObject("AbyssalSlamZone");
            zGo.transform.position = new Vector3(pos.x, pos.y, 0f);
            AbyssalSlamZone zone = zGo.AddComponent<AbyssalSlamZone>();
            zone.Initialize(abyssalWarningSprite, 1.2f, 2, 0.85f);
        }

        // Tambahan cincin 8 bola api dari tubuh Boss
        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            SpawnHellfireOrb((Vector2)transform.position + dir * 1.0f, dir, 5.4f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private void SpawnHellfireOrb(Vector2 origin, Vector2 dir, float speed)
    {
        GameObject orbGo = new GameObject("HellfireOrb");
        orbGo.transform.position = new Vector3(origin.x, origin.y, 0f);
        Projectile2D proj = orbGo.AddComponent<Projectile2D>();
        proj.Launch(dir, speed, 1, false, hellfireOrbSprite, Color.white, 1.1f);
    }

    // ---- Pembungkus animasi (Demon King lama / Zerathul) ----
    private Vector2 ToPlayer()
    {
        return player != null ? (Vector2)(player.position - transform.position) : Vector2.down;
    }

    private void SetMoving(bool moving)
    {
        if (zer != null) zer.SetMove(moving ? ToPlayer() : Vector2.zero);
        else if (anim != null) anim.SetBool("IsMoving", moving);
    }

    private void PlayAttack()
    {
        if (zer != null) zer.Attack(ToPlayer());
        else if (anim != null) anim.SetTrigger("Attack");
    }

    private void PlayCast()
    {
        if (zer != null) zer.Cast(ToPlayer());
        else if (anim != null) anim.SetTrigger("Cast");
    }
}
