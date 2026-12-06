using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class StoryDialogueEntry
{
    public StoryStage requiredStage;
    public DialogueLine[] lines;
    public bool advanceStageOnComplete = true;
    public StoryStage nextStage;

    [Header("Aksi Tambahan Setelah Dialog")]
    public bool grantBlessingOnComplete = false;
    public bool askTeleportToCastle = false;
    public string confirmChoiceText = "Aku siap! Berangkat ke Kastil";
    public string cancelChoiceText = "Sebentar, aku baca buku dulu";
    public DialogueLine[] confirmLines;
    public DialogueLine[] cancelLines;
}

public class NPCDialogue : MonoBehaviour
{
    private static readonly List<NPCDialogue> activeInRange = new List<NPCDialogue>();
    private static int lastInteractFrame = -1;

    [Header("Dialog Cerita Per Tahap")]
    public List<StoryDialogueEntry> storyDialogues = new List<StoryDialogueEntry>();

    [Header("Dialog Santai / Pengingat (Saat Tidak Ada Quest Aktif)")]
    public DialogueLine[] defaultLines;

    [Header("Indikator Cerita (...)")]
    public GameObject storyIndicator;

    private bool playerInRange = false;
    private Transform playerTransform;

    private void Start()
    {
        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnStageChanged += HandleStageChanged;
        }
        UpdateIndicator();
    }

    private void OnDisable()
    {
        activeInRange.Remove(this);
        playerInRange = false;
    }

    private void OnDestroy()
    {
        activeInRange.Remove(this);
        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnStageChanged -= HandleStageChanged;
        }
    }

    private void HandleStageChanged(StoryStage stage)
    {
        UpdateIndicator();
    }

    private void Update()
    {
        if (!playerInRange) return;
        if (GuidebookUI.IsOpen) return;
        if (StoryManager.Instance != null && StoryManager.Instance.IsIntroPending) return;
        if (DialogueManager.Instance == null || !DialogueManager.Instance.CanStartDialogue) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (lastInteractFrame == Time.frameCount) return;

            NPCDialogue best = PickBestNPCInRange();
            if (best != null)
            {
                lastInteractFrame = Time.frameCount;
                best.TryStartDialogue();
            }
        }
    }

    private static NPCDialogue PickBestNPCInRange()
    {
        // Bersihkan referensi null
        for (int i = activeInRange.Count - 1; i >= 0; i--)
        {
            if (activeInRange[i] == null || !activeInRange[i].gameObject.activeInHierarchy)
            {
                activeInRange.RemoveAt(i);
            }
        }

        if (activeInRange.Count == 0) return null;

        NPCDialogue best = null;
        bool bestHasStory = false;
        float bestDistSq = float.MaxValue;

        foreach (NPCDialogue npc in activeInRange)
        {
            bool hasStory = npc.GetActiveStoryEntry() != null;
            float distSq = npc.playerTransform != null
                ? (npc.transform.position - npc.playerTransform.position).sqrMagnitude
                : 0f;

            // Prioritas 1: NPC yang sedang punya dialog cerita utama (indikator "...") selalu didahulukan!
            // Prioritas 2: Jika sama-sama cerita atau sama-sama santai, pilih yang paling dekat dengan Raka.
            if (best == null || (hasStory && !bestHasStory) || (hasStory == bestHasStory && distSq < bestDistSq))
            {
                best = npc;
                bestHasStory = hasStory;
                bestDistSq = distSq;
            }
        }

        return best;
    }

    private void TryStartDialogue()
    {
        StoryDialogueEntry activeEntry = GetActiveStoryEntry();
        if (activeEntry != null && activeEntry.lines != null && activeEntry.lines.Length > 0)
        {
            if (activeEntry.askTeleportToCastle)
            {
                DialogueManager.Instance.StartDialogueWithChoices(
                    activeEntry.lines,
                    activeEntry.confirmChoiceText,
                    activeEntry.cancelChoiceText,
                    (choiceIndex) => HandleTeleportChoice(activeEntry, choiceIndex)
                );
                return;
            }

            DialogueManager.Instance.StartDialogue(activeEntry.lines, () =>
            {
                if (activeEntry.grantBlessingOnComplete && StoryManager.Instance != null)
                {
                    StoryManager.Instance.GrantBlessing();
                }

                if (activeEntry.advanceStageOnComplete && StoryManager.Instance != null)
                {
                    StoryManager.Instance.SetStage(activeEntry.nextStage);
                }
                UpdateIndicator();
            });
            return;
        }

        if (defaultLines != null && defaultLines.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(defaultLines);
        }
    }

    private void HandleTeleportChoice(StoryDialogueEntry entry, int choiceIndex)
    {
        if (choiceIndex == 0)
        {
            if (entry.confirmLines != null && entry.confirmLines.Length > 0)
            {
                DialogueManager.Instance.StartDialogue(entry.confirmLines, () =>
                {
                    if (StoryManager.Instance != null)
                    {
                        StoryManager.Instance.TeleportToCastle();
                    }
                });
            }
            else if (StoryManager.Instance != null)
            {
                StoryManager.Instance.TeleportToCastle();
            }
        }
        else
        {
            if (entry.cancelLines != null && entry.cancelLines.Length > 0)
            {
                DialogueManager.Instance.StartDialogue(entry.cancelLines);
            }
        }
    }

    private StoryDialogueEntry GetActiveStoryEntry()
    {
        if (StoryManager.Instance == null || storyDialogues == null) return null;

        StoryStage current = StoryManager.Instance.currentStage;
        for (int i = 0; i < storyDialogues.Count; i++)
        {
            if (storyDialogues[i] != null && storyDialogues[i].requiredStage == current)
            {
                return storyDialogues[i];
            }
        }
        return null;
    }

    public void UpdateIndicator()
    {
        if (storyIndicator == null) return;

        bool hasActiveStory = GetActiveStoryEntry() != null;
        storyIndicator.SetActive(hasActiveStory);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            playerTransform = other.transform;
            if (!activeInRange.Contains(this)) activeInRange.Add(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            activeInRange.Remove(this);
        }
    }
}
