using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    public static bool HasBlessing { get; set; } = false;

    [Header("Progres Cerita")]
    public StoryStage currentStage = StoryStage.Intro_Summoned;
    public bool autoGrantBlessingInThisScene = false;

    [Header("Dialog Intro Otomatis (Saat Masuk Gereja)")]
    public bool playIntroOnStart = true;
    public float introDelay = 0.15f;
    public DialogueLine[] introLines;

    public bool IsIntroPending { get; private set; }

    public event Action<StoryStage> OnStageChanged;
    public event Action OnBlessingGranted;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (autoGrantBlessingInThisScene)
        {
            HasBlessing = true;
        }
        else if (SceneManager.GetActiveScene().name == "Scene" && currentStage == StoryStage.Intro_Summoned)
        {
            // Mulai fresh dari Gereja -> Blessing belum didapat sampai bicara dengan Uskup
            HasBlessing = false;
        }
    }

    private void Start()
    {
        OnStageChanged?.Invoke(currentStage);

        if (HasBlessing)
        {
            OnBlessingGranted?.Invoke();
        }

        if (playIntroOnStart && currentStage == StoryStage.Intro_Summoned && introLines != null && introLines.Length > 0)
        {
            IsIntroPending = true;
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

        IsIntroPending = false;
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

    public void GrantBlessing()
    {
        HasBlessing = true;
        OnBlessingGranted?.Invoke();

        if (PlayerHUD.Instance != null)
        {
            PlayerHUD.Instance.ShowToast("BLESSING DITERIMA! Semua kekuatan & Buku Petunjuk [B] terbuka!", 4.0f);
        }
    }

    public void TeleportToCastle()
    {
        HasBlessing = true;
        SetStage(StoryStage.BossBattle);
        ScreenFader.EnsureExists().FadeAndLoadScene("Castle", 0.65f);
    }
}
