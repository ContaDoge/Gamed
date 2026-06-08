using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class CreditsManager : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform creditsText;

    [Header("Scroll Settings")]
    public float scrollSpeed = 150f; 
    public float maxTopPosition = 2500f;

    [Header("Routing")]
    public int mainMenuIndex = 0;

    private InputAction skipAction;

    // State Tracking
    private bool isCheckingDialogue = false;
    private bool hasDialogueFinished = false;
    private bool canSkipCredits = false;

    private void Awake()
    {
        skipAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/space");
        skipAction.AddBinding("<Keyboard>/escape");
        skipAction.AddBinding("<Mouse>/leftButton");

        skipAction.performed += ctx =>
        {
            if (canSkipCredits) LoadMainMenu();
        };
    }

    private void OnEnable() => skipAction.Enable();
    private void OnDisable() => skipAction.Disable();

    private IEnumerator Start()
    {
        if (creditsText != null)
        {
            creditsText.gameObject.SetActive(false);
        }

        // Wait 0.1 seconds to give the LevelManager time to open the dialogue box
        yield return new WaitForSeconds(0.1f);

        if (DialogueManager.Instance == null || !DialogueManager.Instance.dialoguePanel.activeInHierarchy)
        {
            // If there's no dialogue after waiting, start the credits safely
            StartCredits();
        }
        else
        {
            // The cutscene is officially playing, so let's start monitoring it
            isCheckingDialogue = true;
        }
    }

    private void Update()
    {
        if (creditsText == null) return;

        // Wait for the cutscene to finish
        if (isCheckingDialogue)
        {
            if (!DialogueManager.Instance.dialoguePanel.activeInHierarchy)
            {
                isCheckingDialogue = false;
                StartCredits();
            }
            return; // Freeze text while dialogue plays
        }

        // Move the text upward
        if (hasDialogueFinished)
        {
            creditsText.anchoredPosition = new Vector2(creditsText.anchoredPosition.x, creditsText.anchoredPosition.y + (scrollSpeed * Time.deltaTime));

            if (creditsText.anchoredPosition.y > maxTopPosition)
            {
                LoadMainMenu();
            }
        }
    }

    private void StartCredits()
    {
        hasDialogueFinished = true;

        if (creditsText != null)
        {
            creditsText.gameObject.SetActive(true);
        }

        StartCoroutine(EnableSkippingWithDelay());
    }

    private IEnumerator EnableSkippingWithDelay()
    {
        // Wait 1 second after the dialogue closes before the player is allowed to skip the credits
        yield return new WaitForSeconds(1.0f);
        canSkipCredits = true;
    }

    private void LoadMainMenu()
    {
        SceneManager.LoadScene(mainMenuIndex);
    }
}