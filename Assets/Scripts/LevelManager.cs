using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Settings")]
    public Transform respawnPoint;

    [Header("Ending Cutscene")]
    [Tooltip("The dialogue to play before loading the next level. Leave empty for no cutscene.")]
    public DialogueLine[] levelEndDialogue;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void RespawnPlayer(GameObject player)
    {
        if (respawnPoint != null)
        {
            player.transform.position = respawnPoint.position;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    public void FinishLevel()
    {
        // If we wrote dialogue for this level, play it first!
        if (levelEndDialogue != null && levelEndDialogue.Length > 0)
        {
            // We pass "LoadNextLevel" as the callback. It won't trigger until the dialogue box closes.
            DialogueManager.Instance.StartDialogue(levelEndDialogue, LoadNextLevel);
        }
        else
        {
            // If there is no dialogue written, just load the next level instantly
            LoadNextLevel();
        }
    }

    private void LoadNextLevel()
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
            SceneManager.LoadScene(0);
        }
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}