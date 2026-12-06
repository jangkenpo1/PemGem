using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class GuidebookUI : MonoBehaviour
{
    public static GuidebookUI Instance { get; private set; }
    public static bool IsOpen { get; private set; } = false;

    [Header("Referensi Panel Buku")]
    public GameObject bookPanel;
    public TMP_Text pageTitleText;
    public TMP_Text pageBodyText;
    public TMP_Text pageNumberText;
    public Button prevButton;
    public Button nextButton;
    public Button closeButton;

    private int currentPage = 0;

    private readonly string[] pageTitles = new string[]
    {
        "BAB I — KEKUATAN BLESSING RAKA",
        "BAB II — CATATAN RAJA IBLIS MALAKOR"
    };

    private readonly string[] pageBodies = new string[]
    {
        "Berkat dari Uskup Valerian telah membangkitkan seluruh kekuatanmu:\n\n" +
        "•  [W A S D / Panah]   Bergerak bebas\n" +
        "•  [Klik Kiri]   Tebasan Pedang Suci (serangan jarak dekat)\n" +
        "•  [Spasi]   Blink Dash (meluncur cepat & kebal serangan sesaat)\n" +
        "•  [Q / Klik Kanan]   Holy Wave (gelombang cahaya jarak jauh)\n" +
        "•  [F]   Blessing Heal (memulihkan +3 HP, jeda 9 detik)\n\n" +
        "Buka atau tutup buku ini kapan saja dengan tombol [B] atau [Tab].",

        "Raja Iblis Malakor bersemayam di ruang singgasana Kastil Utara:\n\n" +
        "•  DARK CLEAVE : Saat ia mengangkat pedang besarnya, segera\n" +
        "   tekan [Spasi] untuk menghindar sebelum tebasannya menyapu!\n" +
        "•  HELLFIRE VOLLEY : Menembakkan bola api gelap ke arahmu.\n" +
        "•  FASE 2 (HP < 50%) : Malakor mengamuk dan memanggil\n" +
        "   ABYSSAL SLAM (lingkaran merah di tanah). Keluar dari lingkaran!\n\n" +
        "Kalahkan Malakor agar gerbang pulang ke dunia aslimu terbuka!"
    };

    private void Awake()
    {
        Instance = this;
        IsOpen = false;
    }

    private void Start()
    {
        if (prevButton != null) prevButton.onClick.AddListener(PrevPage);
        if (nextButton != null) nextButton.onClick.AddListener(NextPage);
        if (closeButton != null) closeButton.onClick.AddListener(CloseBook);

        if (bookPanel != null) bookPanel.SetActive(false);
        RefreshPage();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsOpen = false;
        }
    }

    private void Update()
    {
        if (!StoryManager.HasBlessing) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive) return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.bKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame)
            {
                ToggleBook();
            }
            else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseBook();
            }
        }
    }

    public void ToggleBook()
    {
        if (!StoryManager.HasBlessing) return;
        if (IsOpen) CloseBook();
        else OpenBook();
    }

    public void OpenBook()
    {
        if (bookPanel == null) return;
        IsOpen = true;
        bookPanel.SetActive(true);
        RefreshPage();
    }

    public void CloseBook()
    {
        if (bookPanel == null) return;
        IsOpen = false;
        bookPanel.SetActive(false);
    }

    public void PrevPage()
    {
        currentPage = Mathf.Max(0, currentPage - 1);
        RefreshPage();
    }

    public void NextPage()
    {
        currentPage = Mathf.Min(pageTitles.Length - 1, currentPage + 1);
        RefreshPage();
    }

    private void RefreshPage()
    {
        if (pageTitleText != null) pageTitleText.text = pageTitles[currentPage];
        if (pageBodyText != null) pageBodyText.text = pageBodies[currentPage];
        if (pageNumberText != null) pageNumberText.text = $"Halaman {currentPage + 1} / {pageTitles.Length}";

        if (prevButton != null) prevButton.interactable = currentPage > 0;
        if (nextButton != null) nextButton.interactable = currentPage < pageTitles.Length - 1;
    }
}
