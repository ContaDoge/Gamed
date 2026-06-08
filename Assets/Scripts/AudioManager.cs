using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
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
        if (scene.name.Contains("Credits"))
        {
            if (windSource != null && windSource.isPlaying) windSource.Stop();
            if (rainSource != null && rainSource.isPlaying) rainSource.Stop();
            if (glideSource != null) glideSource.volume = 0f;
            return;
        }

        UpdateAmbience(scene.buildIndex);
    }

    private void UpdateAmbience(int levelIndex)
    {
        if (levelIndex < 4 && rainSource.isPlaying) rainSource.Stop();

        if (levelIndex == 1 || levelIndex == 0)
        {
            if (windSource.isPlaying) windSource.Stop();
            windSource.clip = null;
        }
        else if (levelIndex == 2 || levelIndex == 3)
        {
            ChangeWind(softWind);
        }
        else if (levelIndex >= 4)
        {
            ChangeWind(harshWind);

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

            if (newWind == softWind) windSource.volume = 0.2f;
            else if (newWind == harshWind) windSource.volume = 0.3f;

            windSource.Play();
        }
    }

    public void PlayCrackingIce()
    {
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
        movementSource.clip = skateBraking;
        movementSource.Play();
    }

    public void UpdateGlideVolume(float speedPercentage, bool isBraking)
    {
        if (glideSource == null) return;

        if (isBraking || speedPercentage < 0.05f)
        {
            glideSource.volume = Mathf.Lerp(glideSource.volume, 0f, Time.deltaTime * 15f);
        }
        else
        {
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