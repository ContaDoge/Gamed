using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Settings")]
    public Transform respawnPoint;
    public GameObject overlays;
    public Texture2D cursor;

    [Header("Cutscene")]
    public DialogueLine[] levelEndDialogue;
    public DialogueLine[] levelStartDialogue;

    [Header("Level Complete UI")]
    public GameObject levelCompletePanel;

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
            DialogueManager.Instance.StartDialogue(levelStartDialogue);
        }
    }

    public void RespawnPlayer(GameObject player)
    {
        if (respawnPoint != null)
        {
            // Teleport the player
            player.transform.position = respawnPoint.position;
            AudioManager.Instance.PlayDeathSound();
            // Kill momentum
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            // Reset the Ice
            IceSkater skater = player.GetComponent<IceSkater>();
            if (skater != null)
            {
                skater.ResetCrackedIce();
            }
        }
    }

    public void FinishLevel()
    {
        AudioManager.Instance.PlaySuccessSound();
        // If there is dialogue, play it, then show the Level Complete screen
        if (levelEndDialogue != null && levelEndDialogue.Length > 0)
        {
            DialogueManager.Instance.StartDialogue(levelEndDialogue, ShowLevelCompleteScreen);
        }
        else
        {
            // If there's no dialogue, just show the screen immediately
            ShowLevelCompleteScreen();
        }
    }

    // Opens the UI panel
    private void ShowLevelCompleteScreen()
    {
        if (levelCompletePanel != null)
        {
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
        int nextSceneIndex = currentSceneIndex + 1;

        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            Debug.Log("Game Beaten!");
            LoadMainMenu();
        }
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene(0);
    }

    public void LoadLevelSelect()
    {
        SceneManager.LoadScene(1);
    }
    public void LoadLeve1()
    {
        SceneManager.LoadScene(2);
    }

    public void LoadLevel(int lvlNumber)
    {
        if (lvlNumber < 1 || lvlNumber > 4)
        {
            Debug.LogError($"Level Number {lvlNumber} invalid, cannot load scene.");
            return;
        }

        int sceneListNumber = lvlNumber + 1;

        SceneManager.LoadScene(sceneListNumber);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}