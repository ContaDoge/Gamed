using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [Tooltip("Check 'Loop' on Wind, Rain, and Glide sources!")]
    public AudioSource windSource;
    public AudioSource rainSource;
    public AudioSource sfxSource;
    public AudioSource movementSource;
    public AudioSource glideSource;

    [Header("Environment Ambience")]
    public AudioClip softWind;
    public AudioClip harshWind;
    public AudioClip rain;

    [Header("Sound Effects")]
    public AudioClip crackingIce;
    public AudioClip skateQuiet;
    public AudioClip skateMedium;
    public AudioClip skateLoud;
    public AudioClip skateBraking;
    public AudioClip skateGliding;
    public AudioClip deathSound;
    public AudioClip successSound;

    private float lastCrackingSoundTime = 0f;
    private float crackingCooldown = 0.5f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Start the glide sound looping silently in the background
        if (glideSource != null && skateGliding != null)
        {
            glideSource.clip = skateGliding;
            glideSource.loop = true;
            glideSource.volume = 0f;
            glideSource.Play();
        }
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateAmbience(scene.buildIndex);
    }

    private void UpdateAmbience(int levelIndex)
    {
        // Stop the rain by default unless we are on level 4+
        if (levelIndex < 4 && rainSource.isPlaying) rainSource.Stop();

        if (levelIndex == 1 || levelIndex == 0)
        {
            // Stop the wind completely on the menu!
            if (windSource.isPlaying) windSource.Stop();

            // Clear the clip memory so it can properly restart if we play Level 1 again
            windSource.clip = null;
        }
        // Levels 1 and 2: Soft Wind
        else if (levelIndex == 2 || levelIndex == 3)
        {
            ChangeWind(softWind);
        }
        // Levels 3 and 4+: Harsh Wind
        else if (levelIndex >= 4)
        {
            ChangeWind(harshWind);

            // Level 4: Add the rain!
            if (levelIndex == 5 && !rainSource.isPlaying && rain != null)
            {
                rainSource.clip = rain;
                rainSource.Play();
            }
        }
    }

    private void ChangeWind(AudioClip newWind)
    {
        if (windSource.clip != newWind)
        {
            windSource.clip = newWind;

            if (newWind == softWind)
            {
                windSource.volume = 0.2f; // Very quiet for levels 1 & 2
            }
            else if (newWind == harshWind)
            {
                windSource.volume = 0.3f; // A bit louder and scarier for levels 3 & 4
            }

            windSource.Play();
        }
    }

    public void PlayCrackingIce()
    {
        // If enough time has passed since the last crack, play it again!
        if (Time.time >= lastCrackingSoundTime + crackingCooldown)
        {
            sfxSource.PlayOneShot(crackingIce);
            lastCrackingSoundTime = Time.time;
        }
    }
    public void PlayDeathSound() => sfxSource.PlayOneShot(deathSound);
    public void PlaySuccessSound() => sfxSource.PlayOneShot(successSound);


    public void PlaySkateSound(float speedPercentage)
    {
        AudioClip clipToPlay;

        // Reversed Curve: Loudest when accelerating from 0, quietest at top speed
        if (speedPercentage < 0.4f) clipToPlay = skateLoud;
        else if (speedPercentage < 0.8f) clipToPlay = skateMedium;
        else clipToPlay = skateQuiet;

        if (movementSource.clip != clipToPlay || !movementSource.isPlaying)
        {
            movementSource.clip = clipToPlay;
            movementSource.Play();
        }
    }

    public void PlayBrakingSound()
    {
        // Instantly override the stride sound with the harsh brake
        movementSource.clip = skateBraking;
        movementSource.Play();
    }

    public void UpdateGlideVolume(float speedPercentage, bool isBraking)
    {
        if (glideSource == null) return;

        // If stopped or braking, instantly fade the glide out
        if (isBraking || speedPercentage < 0.05f)
        {
            glideSource.volume = Mathf.Lerp(glideSource.volume, 0f, Time.deltaTime * 15f);
        }
        else
        {
            // Smoothly fade the volume up to match their speed (capped at 0.6 so it doesn't drown out strides)
            float targetVolume = Mathf.Clamp(speedPercentage, 0.1f, 0.6f);
            glideSource.volume = Mathf.Lerp(glideSource.volume, targetVolume, Time.deltaTime * 5f);
        }
    }
    public void PauseAmbience()
    {
        if (windSource != null && windSource.isPlaying) windSource.Pause();
        if (rainSource != null && rainSource.isPlaying) rainSource.Pause();
        if (glideSource != null && glideSource.isPlaying) glideSource.Pause();
    }

    public void ResumeAmbience()
    {
        if (windSource != null) windSource.UnPause();
        if (rainSource != null) rainSource.UnPause();
        if (glideSource != null) glideSource.UnPause();
    }
}