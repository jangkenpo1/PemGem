using UnityEngine;

public class BossArenaTrigger : MonoBehaviour
{
    public DemonKingBoss boss;
    public GameObject arenaBarrier;
    public DialogueLine[] preBossDialogues;

    private bool triggered = false;

    private void Start()
    {
        if (arenaBarrier != null) arenaBarrier.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;

        if (arenaBarrier != null) arenaBarrier.SetActive(true);

        if (preBossDialogues != null && preBossDialogues.Length > 0 && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartDialogue(preBossDialogues, () =>
            {
                if (boss != null) boss.StartBattle();
            });
        }
        else if (boss != null)
        {
            boss.StartBattle();
        }
    }
}
