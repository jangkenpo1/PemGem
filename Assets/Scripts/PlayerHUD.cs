using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    public static PlayerHUD Instance { get; private set; }

    [Header("HUD Pemain")]
    public GameObject hudRoot;
    public Image playerHpFill;
    public TMP_Text playerHpText;
    public TMP_Text skillStatusText;
    public Button bookButton;

    [Header("Notifikasi Toast")]
    public GameObject toastPanel;
    public TMP_Text toastText;

    [Header("HUD Boss (Di Kastil)")]
    public GameObject bossBarRoot;
    public Image bossHpFill;
    public TMP_Text bossNameText;
    public TMP_Text bossHpText;

    [Header("Layar Victory & Defeat")]
    public GameObject victoryPanel;
    public Button victoryMenuButton;
    public Button victoryReplayButton;
    public GameObject defeatPanel;
    public Button defeatRetryButton;
    public Button defeatMenuButton;

    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private Coroutine toastCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
        if (playerGo != null)
        {
            playerHealth = playerGo.GetComponent<PlayerHealth>();
            playerMovement = playerGo.GetComponent<PlayerMovement>();
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdatePlayerHP;
                UpdatePlayerHP(playerHealth.currentHealth, playerHealth.maxHealth);
            }
        }

        if (StoryManager.Instance != null)
        {
            StoryManager.Instance.OnBlessingGranted += RefreshBlessingVisibility;
        }

        if (bookButton != null)
            bookButton.onClick.AddListener(() => GuidebookUI.Instance?.ToggleBook());

        if (victoryMenuButton != null)
            victoryMenuButton.onClick.AddListener(() => GoToScene("MainMenu"));
        if (victoryReplayButton != null)
            victoryReplayButton.onClick.AddListener(() =>
            {
                StoryManager.HasBlessing = false;
                GoToScene("Scene");
            });

        if (defeatRetryButton != null)
            defeatRetryButton.onClick.AddListener(() => GoToScene(SceneManager.GetActiveScene().name));
        if (defeatMenuButton != null)
            defeatMenuButton.onClick.AddListener(() => GoToScene("MainMenu"));

        if (toastPanel != null) toastPanel.SetActive(false);
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);

        RefreshBlessingVisibility();
    }

    private void OnDestroy()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged -= UpdatePlayerHP;
        if (StoryManager.Instance != null) StoryManager.Instance.OnBlessingGranted -= RefreshBlessingVisibility;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (skillStatusText != null && playerMovement != null && StoryManager.HasBlessing)
        {
            string dash = playerMovement.DashCooldownRemaining <= 0.05f ? "SIAP" : $"{playerMovement.DashCooldownRemaining:0.0}s";
            string wave = playerMovement.WaveCooldownRemaining <= 0.05f ? "SIAP" : $"{playerMovement.WaveCooldownRemaining:0.0}s";
            string heal = playerMovement.HealCooldownRemaining <= 0.05f ? "SIAP" : $"{playerMovement.HealCooldownRemaining:0.0}s";
            skillStatusText.text = $"[LMB] Pedang   |   [Spasi] Dash: {dash}   |   [Q/RMB] Wave: {wave}   |   [F] Heal: {heal}";
        }
    }

    public void RefreshBlessingVisibility()
    {
        bool unlocked = StoryManager.HasBlessing || SceneManager.GetActiveScene().name == "Castle";
        if (hudRoot != null) hudRoot.SetActive(unlocked);
        if (bookButton != null) bookButton.gameObject.SetActive(unlocked);
    }

    public void UpdatePlayerHP(int current, int max)
    {
        if (playerHpFill != null) playerHpFill.fillAmount = max > 0 ? (float)current / max : 0f;
        if (playerHpText != null) playerHpText.text = $"HP RAKA: {current} / {max}";
    }

    public void ShowBossBar(string bossName, int current, int max)
    {
        if (bossBarRoot != null) bossBarRoot.SetActive(true);
        if (bossNameText != null) bossNameText.text = bossName;
        UpdateBossHP(current, max);
    }

    public void UpdateBossHP(int current, int max)
    {
        if (bossHpFill != null) bossHpFill.fillAmount = max > 0 ? (float)current / max : 0f;
        if (bossHpText != null) bossHpText.text = $"{current} / {max}";
    }

    public void HideBossBar()
    {
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
    }

    public void ShowToast(string message, float duration = 3.2f)
    {
        if (toastPanel == null || toastText == null) return;
        if (toastCoroutine != null) StopCoroutine(toastCoroutine);
        toastCoroutine = StartCoroutine(ToastRoutine(message, duration));
    }

    private IEnumerator ToastRoutine(string message, float duration)
    {
        toastText.text = message;
        toastPanel.SetActive(true);
        yield return new WaitForSeconds(duration);
        toastPanel.SetActive(false);
        toastCoroutine = null;
    }

    public void ShowVictoryScreen()
    {
        HideBossBar();
        if (victoryPanel != null) victoryPanel.SetActive(true);
    }

    public void ShowDefeatScreen()
    {
        if (defeatPanel != null) defeatPanel.SetActive(true);
    }

    private void GoToScene(string sceneName)
    {
        ScreenFader.EnsureExists().FadeAndLoadScene(sceneName, 0.5f);
    }
}
