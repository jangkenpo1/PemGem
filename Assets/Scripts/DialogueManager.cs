using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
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

    [Header("Pengaturan Efek Ketik")]
    [Tooltip("Jeda waktu antar huruf dalam detik (semakin kecil semakin cepat)")]
    public float typingSpeed = 0.03f;

    public bool isDialogueActive { get; private set; }
    public bool CanStartDialogue => !isDialogueActive && Time.frameCount != endFrame;

    private DialogueLine[] currentLines;
    private int currentIndex;
    private int startFrame;
    private int endFrame = -1;
    private bool isTyping;
    private Coroutine typingCoroutine;
    private Action onDialogueComplete;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void Update()
    {
        if (!isDialogueActive || Time.frameCount == startFrame) return;

        bool interactPressed = Keyboard.current != null &&
            (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);

        if (interactPressed)
        {
            if (isTyping)
            {
                // Langsung tampilkan seluruh kalimat jika tombol ditekan saat sedang mengetik
                CompleteCurrentLine();
            }
            else
            {
                // Lanjut ke kalimat berikutnya jika kalimat sudah selesai diketik
                NextLine();
            }
        }
    }

    public void StartDialogue(DialogueLine[] lines, Action onComplete = null)
    {
        if (lines == null || lines.Length == 0) return;

        isDialogueActive = true;
        startFrame = Time.frameCount;
        currentLines = lines;
        currentIndex = 0;
        onDialogueComplete = onComplete;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);

        StartTypingLine(currentLines[currentIndex]);
    }

    // Overload lama tetap dipertahankan agar kompatibel dengan skrip lain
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
    }

    private void NextLine()
    {
        currentIndex++;

        if (currentIndex < currentLines.Length)
        {
            StartTypingLine(currentLines[currentIndex]);
        }
        else
        {
            EndDialogue();
        }
    }

    private void EndDialogue()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        isTyping = false;
        isDialogueActive = false;
        endFrame = Time.frameCount;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        Action callback = onDialogueComplete;
        onDialogueComplete = null;
        callback?.Invoke();
    }
}
