using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class TutorialManager : MonoBehaviour
{
    [Header("Player Reference")]
    public Rigidbody2D playerRb;

    [Header("Tutorial Panels")]
    public GameObject stridePanel;
    public GameObject brakePanel;
    public GameObject steerPanel;

    [Header("Hide Settings")]
    public float targetSpeed = 4f;
    public float timeToHoldSpeed = 1.5f;
    private float currentSpeedTime = 0f;

    [Header("Stride Animation (A/D)")]
    public Image strideImage;
    public Sprite aPressedSprite;
    public Sprite dPressedSprite;
    public float strideAnimSpeed = 0.5f;

    [Header("Brake Animation (S)")]
    public Image brakeImage;
    public Sprite sUnpressedSprite;
    public Sprite sPressedSprite;
    public float brakeAnimSpeed = 0.5f;

    [Header("Cursor Animation")]
    public RectTransform cursorTransform;
    public float cursorBobSpeed = 5f;
    public float cursorBobAmount = 15f;

    private Vector3 cursorStartPos;
    private bool isInitialized = false;

    private void OnEnable()
    {
        if (cursorTransform != null && !isInitialized)
        {
            cursorStartPos = cursorTransform.anchoredPosition;
            isInitialized = true;
        }

        StartCoroutine(AnimateStride());
        StartCoroutine(AnimateBrake());
    }

    private void Update()
    {
        if (steerPanel != null && steerPanel.activeSelf && cursorTransform != null)
        {
            cursorTransform.anchoredPosition = cursorStartPos + new Vector3(0, Mathf.Sin(Time.time * cursorBobSpeed) * cursorBobAmount, 0);
        }

        if (playerRb != null && playerRb.linearVelocity.magnitude >= targetSpeed)
        {
            // Add time to the clock as long as they are skating fast!
            currentSpeedTime += Time.deltaTime;

            if (currentSpeedTime >= timeToHoldSpeed)
            {
                if (stridePanel != null && stridePanel.activeSelf) stridePanel.SetActive(false);
                if (steerPanel != null && steerPanel.activeSelf) steerPanel.SetActive(false);
            }
        }
        else
        {
            // If they slow down or stop, reset the timer! 
            // They have to prove they can sustain the rhythm.
            currentSpeedTime = 0f;
        }


        if (Keyboard.current.sKey.wasPressedThisFrame)
        {
            if (brakePanel != null && brakePanel.activeSelf)
            {
                StartCoroutine(HideBrakeWithDelay());
            }
        }

        if (!stridePanel.activeSelf && !steerPanel.activeSelf && !brakePanel.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }
    private IEnumerator HideBrakeWithDelay()
    {
        yield return new WaitForSeconds(0.5f);
        if (brakePanel != null) brakePanel.SetActive(false);
    }

    private IEnumerator AnimateStride()
    {
        while (true)
        {
            if (strideImage != null && aPressedSprite != null && dPressedSprite != null)
            {
                strideImage.sprite = aPressedSprite;
                yield return new WaitForSeconds(strideAnimSpeed);
                strideImage.sprite = dPressedSprite;
                yield return new WaitForSeconds(strideAnimSpeed);
            }
            else yield return null;
        }
    }

    private IEnumerator AnimateBrake()
    {
        while (true)
        {
            if (brakeImage != null && sUnpressedSprite != null && sPressedSprite != null)
            {
                brakeImage.sprite = sPressedSprite;
                yield return new WaitForSeconds(brakeAnimSpeed);
                brakeImage.sprite = sUnpressedSprite;
                yield return new WaitForSeconds(brakeAnimSpeed);
            }
            else yield return null;
        }
    }
}