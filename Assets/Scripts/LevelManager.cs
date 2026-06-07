using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Settings")]
    public string levelName = "Frostbite Peak";
    public Transform respawnPoint;
    public GameObject overlays;
    public Texture2D cursor;

    [Header("Cutscene")]
    public DialogueLine[] levelEndDialogue;
    public DialogueLine[] levelStartDialogue;

    [Header("Level Complete UI")]
    public GameObject levelCompletePanel;
    public TextMeshProUGUI levelNameText;
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI deathText;

    [Header("Cinematic Mode")]
    public GameObject[] hudPanels;

    [Header("Transitions")]
    public CanvasGroup fadeGroup;
    [Tooltip("How long it takes to fade in when the level starts")]
    public float startFadeDuration = 2.5f;
    [Tooltip("How long it takes to fade out when you beat the level")]
    public float endFadeDuration = 2f;
    [Tooltip("A snappy, fast fade for dying so the player isn't waiting")]
    public float deathFadeDuration = 0.4f;

    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    private bool isTransitioning = false;

    private float levelTimer = 0f;
    private int deathCount = 0;
    private bool isTimerRunning = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        Cursor.SetCursor(cursor, Vector2.zero, CursorMode.ForceSoftware);
    }

    private void Start()
    {
        if (fadeGroup != null)
        {
            fadeGroup.alpha = 1f;
            fadeGroup.gameObject.SetActive(true);
        }

        if (levelStartDialogue != null && levelStartDialogue.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(levelStartDialogue, StartGameplay);
        }
        else
        {
            StartGameplay();
        }
    }

    private void StartGameplay()
    {
        StartTimer();
        // Pass the Start Duration
        StartCoroutine(FadeFromBlack(startFadeDuration));
    }

    private void StartTimer() => isTimerRunning = true;

    private void Update()
    {
        if (isTimerRunning) levelTimer += Time.deltaTime;
    }

    public void RespawnPlayer(GameObject player)
    {
        if (!isTransitioning)
        {
            StartCoroutine(DeathSequence(player));
        }
    }

    private IEnumerator DeathSequence(GameObject player)
    {
        isTransitioning = true;
        deathCount++;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        IceSkater skater = player.GetComponent<IceSkater>();
        if (skater != null) skater.enabled = false;

        AudioManager.Instance.PlayDeathSound();

        // Pass the FAST Death Duration
        yield return StartCoroutine(FadeToBlack(deathFadeDuration));

        if (respawnPoint != null) player.transform.position = respawnPoint.position;
        if (skater != null) skater.ResetCrackedIce();

        // Pass the FAST Death Duration
        yield return StartCoroutine(FadeFromBlack(deathFadeDuration));

        if (skater != null) skater.enabled = true;
        isTransitioning = false;
    }

    public void FinishLevel()
    {
        if (!isTransitioning)
        {
            StartCoroutine(LevelEndSequence());
        }
    }

    private IEnumerator LevelEndSequence()
    {
        isTransitioning = true;
        isTimerRunning = false;
        AudioManager.Instance.PlaySuccessSound();

        // 1. Fade the gameplay out to black first
        yield return StartCoroutine(FadeToBlack(endFadeDuration));

        // 2. Once the screen is completely black, trigger the cutscene
        if (levelEndDialogue != null && levelEndDialogue.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(levelEndDialogue, ShowLevelCompleteScreen);
        }
        else
        {
            ShowLevelCompleteScreen();
        }
    }

    public void HideHUD()
    {
        if (hudPanels != null)
        {
            foreach (GameObject panel in hudPanels) if (panel != null) panel.SetActive(false);
        }
    }

    public void ShowHUD()
    {
        if (hudPanels != null)
        {
            foreach (GameObject panel in hudPanels) if (panel != null) panel.SetActive(true);
        }
    }

    private void ShowLevelCompleteScreen()
    {
        HideHUD();

        if (levelCompletePanel != null)
        {
            if (levelNameText != null) levelNameText.text = levelName + " — complete";

            if (timeText != null)
            {
                int minutes = Mathf.FloorToInt(levelTimer / 60F);
                int seconds = Mathf.FloorToInt(levelTimer - minutes * 60);
                int milliseconds = Mathf.FloorToInt((levelTimer * 100F) % 100F);
                timeText.text = string.Format("Time: {0:00}:{1:00}.{2:00}", minutes, seconds, milliseconds);
            }

            if (deathText != null) deathText.text = "Deaths: " + deathCount;

            levelCompletePanel.SetActive(true);
        }
        else
        {
            LoadNextLevel();
        }
    }

    private IEnumerator FadeToBlack(float currentDuration)
    {
        if (fadeGroup == null) yield break;

        fadeGroup.gameObject.SetActive(true);
        float timer = 0f;

        while (timer < currentDuration)
        {
            timer += Time.deltaTime;
            fadeGroup.alpha = fadeCurve.Evaluate(timer / currentDuration);
            yield return null;
        }

        fadeGroup.alpha = 1f;
    }

    private IEnumerator FadeFromBlack(float currentDuration)
    {
        if (fadeGroup == null) yield break;

        yield return new WaitForSeconds(0.1f);

        float timer = 0f;

        while (timer < currentDuration)
        {
            timer += Time.deltaTime;

            fadeGroup.alpha = 1f - fadeCurve.Evaluate(timer / currentDuration);

            yield return null;
        }

        fadeGroup.alpha = 0f;
        fadeGroup.gameObject.SetActive(false);
    }

    public void LoadNextLevel()
    {
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        if (currentSceneIndex + 1 < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(currentSceneIndex + 1);
        else LoadMainMenu();
    }

    public void LoadMainMenu() => SceneManager.LoadScene(0);
    public void LoadLevelSelect() => SceneManager.LoadScene(1);
    public void LoadLeve1() => SceneManager.LoadScene(2);

    public void LoadLevel(int lvlNumber)
    {
        if (lvlNumber < 1 || lvlNumber > 4) return;
        SceneManager.LoadScene(lvlNumber + 1);
    }

    public void QuitGame() => Application.Quit();
}