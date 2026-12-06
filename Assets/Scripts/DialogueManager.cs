using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[Serializable]
public struct DialogueLine
{
    public string speakerName;
    [TextArea(2, 5)]
    public string text;
}

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Referensi UI")]
    public GameObject dialoguePanel;
    public TMP_Text speakerNameText;
    public TMP_Text dialogueBodyText;

    [Header("Referensi Pilihan Dialog (Opsional - Otomatis Dibuat Jika Kosong)")]
    public GameObject choiceContainer;
    public Button choiceButton1;
    public TMP_Text choiceButton1Text;
    public Button choiceButton2;
    public TMP_Text choiceButton2Text;

    [Header("Pengaturan Efek Ketik")]
    [Tooltip("Jeda waktu antar huruf dalam detik (semakin kecil semakin cepat)")]
    public float typingSpeed = 0.025f;

    public bool isDialogueActive { get; private set; }
    public bool CanStartDialogue => !isDialogueActive && Time.frameCount != endFrame;

    private DialogueLine[] currentLines;
    private int currentIndex;
    private int startFrame;
    private int endFrame = -1;
    private bool isTyping;
    private bool isWaitingForChoice;
    private Coroutine typingCoroutine;
    private Action onDialogueComplete;

    private string[] pendingChoiceLabels;
    private Action<int> pendingChoiceCallback;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        EnsureChoiceUI();
        if (choiceContainer != null) choiceContainer.SetActive(false);
    }

    private void Update()
    {
        if (!isDialogueActive || Time.frameCount == startFrame) return;

        if (isWaitingForChoice)
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectChoice(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectChoice(1);
            }
            return;
        }

        bool interactPressed = Keyboard.current != null &&
            (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);

        if (interactPressed)
        {
            if (isTyping)
            {
                CompleteCurrentLine();
            }
            else
            {
                NextLine();
            }
        }
    }

    public void StartDialogue(DialogueLine[] lines, Action onComplete = null)
    {
        if (lines == null || lines.Length == 0) return;

        pendingChoiceLabels = null;
        pendingChoiceCallback = null;
        isWaitingForChoice = false;
        if (choiceContainer != null) choiceContainer.SetActive(false);

        isDialogueActive = true;
        startFrame = Time.frameCount;
        currentLines = lines;
        currentIndex = 0;
        onDialogueComplete = onComplete;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        StartTypingLine(currentLines[currentIndex]);
    }

    public void StartDialogueWithChoices(DialogueLine[] lines, string choice1Label, string choice2Label, Action<int> onChoiceSelected)
    {
        if (lines == null || lines.Length == 0) return;

        EnsureChoiceUI();
        pendingChoiceLabels = new string[] { choice1Label, choice2Label };
        pendingChoiceCallback = onChoiceSelected;
        isWaitingForChoice = false;
        if (choiceContainer != null) choiceContainer.SetActive(false);

        isDialogueActive = true;
        startFrame = Time.frameCount;
        currentLines = lines;
        currentIndex = 0;
        onDialogueComplete = null;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        StartTypingLine(currentLines[currentIndex]);
    }

    public void StartDialogue(string speaker, string[] lines, Action onComplete = null)
    {
        if (lines == null || lines.Length == 0) return;

        DialogueLine[] converted = new DialogueLine[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            converted[i] = new DialogueLine
            {
                speakerName = speaker,
                text = lines[i]
            };
        }

        StartDialogue(converted, onComplete);
    }

    private void StartTypingLine(DialogueLine line)
    {
        if (speakerNameText != null)
        {
            speakerNameText.text = line.speakerName;
        }

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }
        typingCoroutine = StartCoroutine(TypeLineRoutine(line.text));
    }

    private IEnumerator TypeLineRoutine(string line)
    {
        isTyping = true;
        dialogueBodyText.text = line;
        dialogueBodyText.maxVisibleCharacters = 0;

        dialogueBodyText.ForceMeshUpdate();
        int totalCharacters = dialogueBodyText.textInfo.characterCount;

        for (int i = 1; i <= totalCharacters; i++)
        {
            dialogueBodyText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
        typingCoroutine = null;

        // Jika ini baris terakhir dan ada tombol pilihan, tampilkan langsung
        if (currentIndex == currentLines.Length - 1 && pendingChoiceLabels != null)
        {
            ShowChoices();
        }
    }

    private void CompleteCurrentLine()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        dialogueBodyText.ForceMeshUpdate();
        dialogueBodyText.maxVisibleCharacters = dialogueBodyText.textInfo.characterCount;
        isTyping = false;

        if (currentIndex == currentLines.Length - 1 && pendingChoiceLabels != null)
        {
            ShowChoices();
        }
    }

    private void NextLine()
    {
        currentIndex++;

        if (currentIndex < currentLines.Length)
        {
            StartTypingLine(currentLines[currentIndex]);
        }
        else if (pendingChoiceLabels != null)
        {
            ShowChoices();
        }
        else
        {
            EndDialogue();
        }
    }

    private void ShowChoices()
    {
        EnsureChoiceUI();
        isWaitingForChoice = true;
        if (choiceContainer != null) choiceContainer.SetActive(true);

        if (choiceButton1Text != null && pendingChoiceLabels.Length > 0)
            choiceButton1Text.text = "[1]  " + pendingChoiceLabels[0];
        if (choiceButton2Text != null && pendingChoiceLabels.Length > 1)
            choiceButton2Text.text = "[2]  " + pendingChoiceLabels[1];

        if (choiceContainer != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(choiceContainer.GetComponent<RectTransform>());
        }
    }

    private void SelectChoice(int index)
    {
        if (!isWaitingForChoice) return;

        isWaitingForChoice = false;
        if (choiceContainer != null) choiceContainer.SetActive(false);

        Action<int> cb = pendingChoiceCallback;
        pendingChoiceLabels = null;
        pendingChoiceCallback = null;

        EndDialogue();
        cb?.Invoke(index);
    }

    private void EndDialogue()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        isTyping = false;
        isWaitingForChoice = false;
        isDialogueActive = false;
        endFrame = Time.frameCount;
        if (choiceContainer != null) choiceContainer.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        Action callback = onDialogueComplete;
        onDialogueComplete = null;
        callback?.Invoke();
    }

    private void EnsureChoiceUI()
    {
        if (choiceContainer != null || dialoguePanel == null) return;

        GameObject container = new GameObject("ChoiceContainer", typeof(RectTransform));
        container.transform.SetParent(dialoguePanel.transform, false);
        RectTransform crt = container.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(1f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 0f);
        crt.anchoredPosition = new Vector2(-40f, 18f);
        crt.sizeDelta = new Vector2(680f, 156f);

        VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.LowerRight;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        TMP_FontAsset font = speakerNameText != null ? speakerNameText.font : null;

        choiceButton1 = CreateChoiceButton(container.transform, "ChoiceBtn1", new Color(0.14f, 0.16f, 0.24f, 0.96f), new Color(0.96f, 0.81f, 0.33f, 1f), font, out choiceButton1Text);
        choiceButton2 = CreateChoiceButton(container.transform, "ChoiceBtn2", new Color(0.14f, 0.16f, 0.24f, 0.96f), new Color(0.92f, 0.90f, 0.85f, 1f), font, out choiceButton2Text);

        choiceButton1.onClick.AddListener(() => SelectChoice(0));
        choiceButton2.onClick.AddListener(() => SelectChoice(1));

        choiceContainer = container;
        choiceContainer.SetActive(false);
    }

    private Button CreateChoiceButton(Transform parent, string name, Color bgColor, Color textColor, TMP_FontAsset font, out TMP_Text label)
    {
        GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGo.transform.SetParent(parent, false);

        Image img = btnGo.GetComponent<Image>();
        img.color = bgColor;

        Outline outline = btnGo.GetComponent<Outline>();
        outline.effectColor = new Color(0.92f, 0.74f, 0.26f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        Button btn = btnGo.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.2f, 1.05f, 1f);
        cb.pressedColor = new Color(0.8f, 0.75f, 0.65f, 1f);
        btn.colors = cb;

        GameObject txtGo = new GameObject("Label", typeof(RectTransform));
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(22f, 4f);
        trt.offsetMax = new Vector2(-22f, -4f);

        TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = 30f;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        label = tmp;
        return btn;
    }
}
