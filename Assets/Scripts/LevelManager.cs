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
        if (levelStartDialogue != null && levelStartDialogue.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(levelStartDialogue, StartTimer);
        }
        else
        {
            StartTimer();
        }
    }

    private void StartTimer() => isTimerRunning = true;

    private void Update()
    {
        if (isTimerRunning) levelTimer += Time.deltaTime;
    }

    public void RespawnPlayer(GameObject player)
    {
        deathCount++;

        if (respawnPoint != null)
        {
            player.transform.position = respawnPoint.position;
            AudioManager.Instance.PlayDeathSound();

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            IceSkater skater = player.GetComponent<IceSkater>();
            if (skater != null) skater.ResetCrackedIce();
        }
    }

    public void FinishLevel()
    {
        isTimerRunning = false;
        AudioManager.Instance.PlaySuccessSound();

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
            foreach (GameObject panel in hudPanels)
            {
                if (panel != null) panel.SetActive(false);
            }
        }
    }

    public void ShowHUD()
    {
        if (hudPanels != null)
        {
            foreach (GameObject panel in hudPanels)
            {
                if (panel != null) panel.SetActive(true);
            }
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
            Debug.LogWarning("No Level Complete Panel assigned! Loading next level automatically.");
            LoadNextLevel();
        }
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