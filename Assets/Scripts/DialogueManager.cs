using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public enum PortraitPosition { Left, Right, None }

[System.Serializable]
public class DialogueLine
{
    public string characterName;
    [TextArea(3, 10)]
    public string text;
    public Sprite characterPortrait;
    public PortraitPosition portraitPosition;
    public Sprite backgroundImage;
}

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Main UI")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI dialogueText;
    public Image backgroundImage;

    [Header("Left Side UI")]
    public GameObject leftNamePanel;
    public TextMeshProUGUI leftNameText;
    public Image leftPortraitImage;

    [Header("Right Side UI")]
    public GameObject rightNamePanel;
    public TextMeshProUGUI rightNameText;
    public Image rightPortraitImage;

    [Header("Settings")]
    public float typingSpeed = 0.04f;

    private Queue<DialogueLine> linesQueue;
    private bool isTyping = false;
    private string currentLineText = "";

    private InputAction continueAction;
    private Action onDialogueEndCallback;

    private bool isDialogueActive = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        linesQueue = new Queue<DialogueLine>();

        continueAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/space");
        continueAction.AddBinding("<Mouse>/leftButton");
        continueAction.performed += ctx => DisplayNextLine();
    }

    void OnEnable() => continueAction.Enable();
    void OnDisable() => continueAction.Disable();

    public void StartDialogue(DialogueLine[] lines, Action onEnd = null)
    {
        onDialogueEndCallback = onEnd;
        isDialogueActive = true;

        dialoguePanel.SetActive(true);
        if (backgroundImage != null) backgroundImage.gameObject.SetActive(false);

        if (AudioManager.Instance != null) AudioManager.Instance.PauseAmbience();

        if (LevelManager.Instance != null) LevelManager.Instance.HideHUD();

        linesQueue.Clear();
        foreach (DialogueLine line in lines) linesQueue.Enqueue(line);

        DisplayNextLine();
    }

    public void DisplayNextLine()
    {
        if (!isDialogueActive) return;

        if (isTyping)
        {
            StopAllCoroutines();
            dialogueText.text = currentLineText;
            isTyping = false;
            return;
        }

        if (linesQueue.Count == 0)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = linesQueue.Dequeue();

        if (string.IsNullOrWhiteSpace(line.text)) dialoguePanel.SetActive(false);
        else dialoguePanel.SetActive(true);

        if (line.backgroundImage != null && backgroundImage != null)
        {
            backgroundImage.gameObject.SetActive(true);
            backgroundImage.sprite = line.backgroundImage;
        }

        if (leftPortraitImage != null) leftPortraitImage.gameObject.SetActive(false);
        if (rightPortraitImage != null) rightPortraitImage.gameObject.SetActive(false);
        if (leftNamePanel != null) leftNamePanel.SetActive(false);
        if (rightNamePanel != null) rightNamePanel.SetActive(false);

        if (line.portraitPosition == PortraitPosition.Left)
        {
            if (leftNamePanel != null) leftNamePanel.SetActive(true);
            if (leftNameText != null) leftNameText.text = line.characterName;
            if (leftPortraitImage != null && line.characterPortrait != null)
            {
                leftPortraitImage.gameObject.SetActive(true);
                leftPortraitImage.sprite = line.characterPortrait;
            }
        }
        else if (line.portraitPosition == PortraitPosition.Right)
        {
            if (rightNamePanel != null) rightNamePanel.SetActive(true);
            if (rightNameText != null) rightNameText.text = line.characterName;
            if (rightPortraitImage != null && line.characterPortrait != null)
            {
                rightPortraitImage.gameObject.SetActive(true);
                rightPortraitImage.sprite = line.characterPortrait;
            }
        }

        currentLineText = line.text;
        StartCoroutine(TypeSentence(line.text));
    }

    IEnumerator TypeSentence(string sentence)
    {
        dialogueText.text = "";
        isTyping = true;

        if (!string.IsNullOrWhiteSpace(sentence))
        {
            foreach (char letter in sentence.ToCharArray())
            {
                dialogueText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }
        }

        isTyping = false;
    }

    public void EndDialogue()
    {
        isDialogueActive = false;

        dialoguePanel.SetActive(false);
        if (backgroundImage != null) backgroundImage.gameObject.SetActive(false);

        if (AudioManager.Instance != null) AudioManager.Instance.ResumeAmbience();

        if (LevelManager.Instance != null) LevelManager.Instance.ShowHUD();

        if (onDialogueEndCallback != null) onDialogueEndCallback.Invoke();
    }
}