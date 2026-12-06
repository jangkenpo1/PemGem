using UnityEngine;

public class ZerathulAI : MonoBehaviour
{
    public Transform target;
    public float moveSpeed = 1.5f;
    public float attackRange = 1.2f;
    public float attackCooldown = 2f;

    ZerathulAnimation anim;
    float nextAttack;

    void Start()
    {
        anim = GetComponent<ZerathulAnimation>();
    }

    void Update()
    {
        if (target == null) return;

        Vector2 toTarget = target.position - transform.position;

        if (toTarget.magnitude > attackRange)
        {
            Vector2 dir = toTarget.normalized;
            transform.position += (Vector3)(dir * moveSpeed * Time.deltaTime);
            anim.SetMove(new Vector2(dir.x, dir.y * 0.4f));
        }
        else
        {
            anim.SetMove(Vector2.zero);
            if (Time.time >= nextAttack)
            {
                anim.Attack(new Vector2(toTarget.x, toTarget.y * 0.4f));
                nextAttack = Time.time + attackCooldown;
            }
        }
    }
}