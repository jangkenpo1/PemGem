using UnityEngine;
using UnityEngine.InputSystem;

// Memilih animasi Zerathul berdasarkan arah gerak.
// Nama state di Animator harus: Idle_Down, Walk_Down, Attack_Down, dst. (Up, Left, Right).
[RequireComponent(typeof(Animator))]
public class ZerathulAnimation : MonoBehaviour
{
    public enum Dir { Down, Up, Left, Right }

    [Header("Serangan")]
    public float attackDuration = 0.5f; // 6 frame / 12 FPS

    [Header("Cast & Death")]
    public float castDuration = 0.6f;   // sesuaikan jumlah frame / FPS clip Cast
    public float deathDuration = 1.2f;  // sesuaikan clip Death

    [Header("Uji coba (hapus centang kalau sudah dikontrol AI)")]
    public bool testKeys = true;        // IJKL = jalan, Space = serang
    public float testSpeed = 2f;

    Animator anim;
    Dir facing = Dir.Down;
    bool moving;
    float attackUntil;
    bool dead;
    string current;

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        if (dead) return;
        if (testKeys) ReadTestKeys();

        if (Time.time < attackUntil) return; // biarkan animasi serangan selesai

        Play((moving ? "Walk_" : "Idle_") + facing);
    }

    // Panggil dari AI/skrip lain tiap frame dengan arah gerak (Vector2.zero = diam)
    public void SetMove(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f)
        {
            facing = ToDir(direction);
            moving = true;
        }
        else
        {
            moving = false;
        }
    }

    // Hadapkan ke target, lalu serang
    public void Attack(Vector2 towardDirection)
    {
        if (towardDirection.sqrMagnitude > 0.0001f) facing = ToDir(towardDirection);
        Attack();
    }

    public void Attack()
    {
        if (dead || Time.time < attackUntil) return;
        current = "Attack_" + facing;
        anim.Play(current, 0, 0f);
        attackUntil = Time.time + attackDuration;
    }

    // Cast: coba Cast_<Arah>, lalu "Cast", lalu jatuh ke Attack_<Arah>
    public void Cast(Vector2 towardDirection)
    {
        if (dead) return;
        if (towardDirection.sqrMagnitude > 0.0001f) facing = ToDir(towardDirection);
        string st = FirstState("Cast_" + facing, "Cast", "Attack_" + facing);
        if (st == null) return;
        current = st;
        anim.Play(st, 0, 0f);
        attackUntil = Time.time + castDuration;
    }

    // Death: coba Death_<Arah>, lalu "Death", lalu "Die"
    public void Die()
    {
        if (dead) return;
        dead = true;
        string st = FirstState("Death_" + facing, "Death", "Die", "Death_Down");
        if (st != null) anim.Play(st, 0, 0f);
    }

    // Hadap target saat diam
    public void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f) facing = ToDir(direction);
    }

    string FirstState(params string[] names)
    {
        foreach (var n in names)
            if (anim.HasState(0, Animator.StringToHash(n))) return n;
        return null;
    }

    void Play(string stateName)
    {
        if (stateName == current) return;
        current = stateName;
        anim.Play(stateName);
    }

    static Dir ToDir(Vector2 v)
    {
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) return v.x > 0 ? Dir.Right : Dir.Left;
        return v.y > 0 ? Dir.Up : Dir.Down;
    }

    void ReadTestKeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        Vector2 v = Vector2.zero;
        if (kb.iKey.isPressed) v.y += 1;
        if (kb.kKey.isPressed) v.y -= 1;
        if (kb.jKey.isPressed) v.x -= 1;
        if (kb.lKey.isPressed) v.x += 1;

        if (Time.time >= attackUntil && v != Vector2.zero)
        {
            SetMove(v);
            transform.position += (Vector3)(v.normalized * testSpeed * Time.deltaTime);
        }

        if (kb.spaceKey.wasPressedThisFrame) Attack();
    }
}
