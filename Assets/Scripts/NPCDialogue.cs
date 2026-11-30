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
}

public class NPCDialogue : MonoBehaviour
{
    [Header("Dialog Cerita Per Tahap")]
    public List<StoryDialogueEntry> storyDialogues = new List<StoryDialogueEntry>();

    [Header("Dialog Santai / Pengingat (Saat Tidak Ada Quest Aktif)")]
    public DialogueLine[] defaultLines;

    [Header("Indikator Cerita (...)")]
    public GameObject storyIndicator;

    private bool playerInRange = false;

    private void Start()
    {
        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnStageChanged += HandleStageChanged;
        }
        UpdateIndicator();
    }

    private void OnDestroy()
    {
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
        if (DialogueManager.Instance == null || !DialogueManager.Instance.CanStartDialogue) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TryStartDialogue();
        }
    }

    private void TryStartDialogue()
    {
        StoryDialogueEntry activeEntry = GetActiveStoryEntry();
        if (activeEntry != null && activeEntry.lines != null && activeEntry.lines.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(activeEntry.lines, () =>
            {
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
        if (other.CompareTag("Player")) playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = false;
    }
}
