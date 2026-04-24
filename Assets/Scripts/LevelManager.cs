using UnityEngine;
using UnityEngine.SceneManagement; 

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Settings")]
    [Tooltip("Drag the object representing your spawn point here.")]
    public Transform respawnPoint;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Called by the player when they hit a spike
    public void RespawnPlayer(GameObject player)
    {
        if (respawnPoint != null)
        {
            // 1. Teleport player to the start
            player.transform.position = respawnPoint.position;

            // 2. Kill their momentum so they don't slide immediately upon respawning
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            Debug.LogWarning("LevelManager: No Respawn Point assigned!");
        }
    }

    
    public void LoadNextLevel()
    {
        // Get the index number of the current level
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        int nextSceneIndex = currentSceneIndex + 1;

        // Check if a "next level" actually exists in our build settings
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            Debug.Log("You beat the final level!");
            SceneManager.LoadScene(0);
        }
    }
    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }
}