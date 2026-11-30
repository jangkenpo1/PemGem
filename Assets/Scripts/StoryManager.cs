using System;
using System.Collections;
using UnityEngine;

public enum StoryStage
{
    Intro_Summoned = 0,
    TalkToBishop_Blessing = 1,
    AfterBlessing_Ready = 2,
    BossBattle = 3,
    Victory = 4
}

public class StoryManager : MonoBehaviour
{
    public static StoryManager Instance { get; private set; }

    [Header("Progres Cerita")]
    public StoryStage currentStage = StoryStage.Intro_Summoned;

    [Header("Dialog Intro Otomatis (Saat Masuk Gereja)")]
    public bool playIntroOnStart = true;
    public float introDelay = 0.4f;
    public DialogueLine[] introLines;

    public event Action<StoryStage> OnStageChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        OnStageChanged?.Invoke(currentStage);

        if (playIntroOnStart && currentStage == StoryStage.Intro_Summoned && introLines != null && introLines.Length > 0)
        {
            StartCoroutine(PlayIntroRoutine());
        }
    }

    private IEnumerator PlayIntroRoutine()
    {
        yield return new WaitForSeconds(introDelay);

        while (DialogueManager.Instance == null)
        {
            yield return null;
        }

        DialogueManager.Instance.StartDialogue(introLines, OnIntroFinished);
    }

    private void OnIntroFinished()
    {
        if (currentStage == StoryStage.Intro_Summoned)
        {
            SetStage(StoryStage.TalkToBishop_Blessing);
        }
    }

    public void SetStage(StoryStage newStage)
    {
        if (currentStage == newStage) return;

        currentStage = newStage;
        OnStageChanged?.Invoke(currentStage);
    }
}
