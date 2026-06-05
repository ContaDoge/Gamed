using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;


[RequireComponent(typeof(Rigidbody2D))]
public class IceSkater : MonoBehaviour
{
    [Header("Skating Mechanics")]
    public float strideForce = 2f;
    public float maxSpeed = 10f;
    public float turnSpeed = 10f;

    [Header("Environment & Tilemaps")]
    public float iceDrag = 0.5f;
    public float glideSteering = 3f;
    [Space(10)]
    public float snowDrag = 4f;        // Heavy drag for snow
    public float fastIceDrag = 0.1f;   // Very slippery
    public float fastIceMultiplier = 1.5f; // Multiply max speed by this on fast ice

    [Header("Cracking Ice Mechanics")]
    public TileBase normalIceTile;
    public TileBase animatedIceTile;
    public TileBase waterTile;
    public float iceBreakTime = 2.3f;

    public GameObject waterDeathPrefab;
    private List<GameObject> activeWaterHazards = new List<GameObject>();

    private HashSet<Vector3Int> breakingTiles = new HashSet<Vector3Int>();
    private Tilemap activeIceTilemap;
    private Collider2D playerCollider;

    [Header("Advanced: Cruise Control & Braking")]
    [Range(0.5f, 1f)]
    public float cruiseThreshold = 0.9f;
    public float sharpTurnAngle = 50f;
    public float brakeDrag = 3f;

    [Header("Visual Feedback")]
    public SpriteRenderer spriteRenderer;
    public Color normalColor = Color.blue;
    public Color cruiseColor = Color.green;
    public Color sharpTurnColor = new Color(1f, 0.5f, 0f);
    public Color brakeColor = Color.red;
    public Color snowColor = Color.white;
    public Color fastIceColor = Color.cyan;

    [Header("Audio Settings")]
    public float strideSoundCooldown = 0.4f;

    private float lastStrideSoundTime = 0f;
    private bool wasBrakingLastFrame = false;

    private Rigidbody2D rb;

    private enum StrideLeg { None, Left, Right }
    private StrideLeg lastLeg = StrideLeg.None;

    private InputAction leftStrideAction;
    private InputAction rightStrideAction;
    private InputAction brakeAction;

    private Vector2 currentAimDirection = Vector2.up;

    // Tracking Tilemap Surfaces
    private bool isInSnow = false;
    private bool isInFastIce = false;

    //Animation variables
    public Animator PlayerAnimator;


    void Awake()
    {
        PlayerAnimator = GetComponent<Animator>();

        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

        rb.gravityScale = 0f;
        rb.linearDamping = iceDrag;
        rb.freezeRotation = true;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        leftStrideAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/a");
        rightStrideAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/d");
        brakeAction = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/s");

        leftStrideAction.performed += ctx => Stride(StrideLeg.Left);
        rightStrideAction.performed += ctx => Stride(StrideLeg.Right);
    }

    void OnEnable()
    {
        leftStrideAction.Enable();
        rightStrideAction.Enable();
        brakeAction.Enable();
    }

    void OnDisable()
    {
        leftStrideAction.Disable();
        rightStrideAction.Disable();
        brakeAction.Disable();
    }

    private void Stride(StrideLeg leg)
    {
        // If the dialogue box is open, ignore the stride input!
        if (DialogueManager.Instance != null && DialogueManager.Instance.dialoguePanel.activeInHierarchy) return;

        if (leg != lastLeg)
        {
            float allowedSpeedLimit = isInFastIce ? (maxSpeed * fastIceMultiplier) : maxSpeed;

            if (rb.linearVelocity.magnitude < allowedSpeedLimit)
            {
                rb.AddForce(currentAimDirection * strideForce, ForceMode2D.Impulse);

                if (Time.time >= lastStrideSoundTime + strideSoundCooldown)
                {
                    // --- NEW: Calculate how fast we are going relative to our maximum possible speed ---
                    float absoluteMax = maxSpeed * fastIceMultiplier;
                    float speedPercentage = rb.linearVelocity.magnitude / absoluteMax;

                    // Pass that percentage to the audio manager so it picks the right file!
                    AudioManager.Instance.PlaySkateSound(speedPercentage);

                    lastStrideSoundTime = Time.time;
                }
            }

            lastLeg = leg;
        }
    }

    void Update()
    {
        HandleSteering();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        float currentSpeed = rb.linearVelocity.magnitude;
        float absoluteMaxSpeed = maxSpeed * fastIceMultiplier;

        if (currentSpeed > absoluteMaxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * absoluteMaxSpeed;
            currentSpeed = absoluteMaxSpeed;
        }

        if (currentSpeed > 0.1f)
        {
            Vector2 targetVelocityDirection = currentAimDirection * currentSpeed;
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVelocityDirection, glideSteering * Time.fixedDeltaTime).normalized * currentSpeed;
        }

        HandleMomentumAndDrag(currentSpeed);

        // --- NEW: Send the current speed to the AudioManager to adjust the gliding hiss! ---
        if (AudioManager.Instance != null)
        {
            float speedPercentage = currentSpeed / absoluteMaxSpeed;
            bool isBraking = brakeAction.IsPressed();

            AudioManager.Instance.UpdateGlideVolume(speedPercentage, isBraking);
        }
    }

    private void HandleMomentumAndDrag(float currentSpeed)
    {
        float angleToAim = Vector2.Angle(rb.linearVelocity, currentAimDirection);
        bool isTurningSharply = angleToAim > sharpTurnAngle;
        bool isBraking = brakeAction.IsPressed();

        if (isBraking && !wasBrakingLastFrame && currentSpeed > 1f)
        {
            AudioManager.Instance.PlayBrakingSound();
        }
        wasBrakingLastFrame = isBraking;

        // 1. SNOW STATE
        if (isInSnow)
        {
            rb.linearDamping = snowDrag;
           // UpdateColor(snowColor);
        }
        // 2. BRAKING STATE
        else if (isBraking)
        {
            rb.linearDamping = brakeDrag;
           // UpdateColor(brakeColor);
        }
        // 3. FAST ICE STATE
        else if (isInFastIce)
        {
            rb.linearDamping = fastIceDrag;
           // UpdateColor(fastIceColor);
        }
        // 4. CRUISE CONTROL STATE
        else if (currentSpeed >= (maxSpeed * cruiseThreshold) && !isTurningSharply)
        {
            rb.linearDamping = 0f;
           // UpdateColor(cruiseColor);
        }
        // 5. NORMAL SKATING / TURNING STATE
        else
        {
            rb.linearDamping = iceDrag;
           // if (isTurningSharply && currentSpeed > 2f) UpdateColor(sharpTurnColor);
           // else UpdateColor(normalColor);
        }
    }

    private void HandleSteering()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.dialoguePanel.activeInHierarchy) return;

        if (Camera.main == null || Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 playerScreenPos = Camera.main.WorldToScreenPoint(transform.position);
        Vector2 targetDirection = (mousePos - playerScreenPos).normalized;

        if (targetDirection.sqrMagnitude > 0.01f)
        {
            currentAimDirection = Vector3.Slerp(currentAimDirection, targetDirection, turnSpeed * Time.deltaTime);
        }
    }


    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Snow")) isInSnow = true;
        if (collision.CompareTag("FastIce")) isInFastIce = true;
        if (collision.CompareTag("Spike"))
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.RespawnPlayer(this.gameObject);
            }
        }

        if (collision.CompareTag("Finish"))
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.FinishLevel();


                  rb.linearVelocity = Vector2.zero;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Snow")) isInSnow = false;
        if (collision.CompareTag("FastIce")) isInFastIce = false;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("CrackingIce"))
        {
            if (activeIceTilemap == null)
            {
                activeIceTilemap = collision.GetComponent<Tilemap>();
            }

            if (activeIceTilemap != null && playerCollider != null)
            {  
                Vector3Int minCell = activeIceTilemap.WorldToCell(playerCollider.bounds.min);
                Vector3Int maxCell = activeIceTilemap.WorldToCell(playerCollider.bounds.max);

                for (int x = minCell.x; x <= maxCell.x; x++)
                {
                    for (int y = minCell.y; y <= maxCell.y; y++)
                    {
                        Vector3Int cellPos = new Vector3Int(x, y, minCell.z);
                        TileBase currentTile = activeIceTilemap.GetTile(cellPos);

                        if (currentTile != null && currentTile != animatedIceTile && currentTile != waterTile && !breakingTiles.Contains(cellPos))
                        {
                            StartCoroutine(BreakIceRoutine(activeIceTilemap, cellPos));
                        }
                    }
                }
            }
        }
    }

    private IEnumerator BreakIceRoutine(Tilemap tilemap, Vector3Int cellPos)
    {
        breakingTiles.Add(cellPos);
        tilemap.SetTile(cellPos, animatedIceTile);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCrackingIce();
        }

        yield return new WaitForSeconds(iceBreakTime);

        // 1. Visually change the tile to water
        tilemap.SetTile(cellPos, waterTile);

        // 2. Find the exact center of this specific grid square
        Vector3 centerPosition = tilemap.GetCellCenterWorld(cellPos);

        // 3. Spawn our invisible "Spike" prefab perfectly in the center of the water!
        GameObject hazard = Instantiate(waterDeathPrefab, centerPosition, Quaternion.identity);

        // 4. Add it to a list so we remember to delete it if the player dies
        activeWaterHazards.Add(hazard);
    }

    private void UpdateColor(Color newColor)
    {
        if (spriteRenderer != null && spriteRenderer.color != newColor)
        {
            spriteRenderer.color = newColor;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 baseDirection = transform.up;
        if (Application.isPlaying)
        {
            baseDirection = rb.linearVelocity.sqrMagnitude > 0.1f ? (Vector3)rb.linearVelocity.normalized : (Vector3)currentAimDirection;
        }

        Vector3 leftBoundary = Quaternion.Euler(0, 0, -sharpTurnAngle) * baseDirection;
        UnityEditor.Handles.color = new Color(1f, 0.5f, 0f, 0.15f);
        UnityEditor.Handles.DrawSolidArc(transform.position, Vector3.forward, leftBoundary, sharpTurnAngle * 2, 3f);
        UnityEditor.Handles.color = new Color(1f, 0.5f, 0f, 0.8f);
        UnityEditor.Handles.DrawWireArc(transform.position, Vector3.forward, leftBoundary, sharpTurnAngle * 2, 3f);

        Vector3 rightBoundary = Quaternion.Euler(0, 0, sharpTurnAngle) * baseDirection;
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        Gizmos.DrawRay(transform.position, leftBoundary * 3f);
        Gizmos.DrawRay(transform.position, rightBoundary * 3f);

        if (Application.isPlaying && rb != null && rb.linearVelocity.sqrMagnitude > 0.1f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, rb.linearVelocity.normalized * 3.5f);
        }
    }
#endif

    private void UpdateAnimator()
    {
        //tell the Animator where the player is looking -> Blend Tree is updated
        PlayerAnimator.SetFloat("lookX", currentAimDirection.x);
        PlayerAnimator.SetFloat("lookY", currentAimDirection.y);
    }

    public void ResetCrackedIce()
    {
        StopAllCoroutines();

        if (activeIceTilemap != null)
        {
            foreach (Vector3Int cell in breakingTiles)
            {
                activeIceTilemap.SetTile(cell, normalIceTile);
            }
        }

        breakingTiles.Clear();

        foreach (GameObject hazard in activeWaterHazards)
        {
            if (hazard != null)
            {
                Destroy(hazard);
            }
        }
        activeWaterHazards.Clear();
    }
}