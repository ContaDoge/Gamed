using UnityEngine;
using UnityEngine.InputSystem;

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

        // 1. Calculate the absolute maximum speed the game ever allows
        float absoluteMaxSpeed = maxSpeed * fastIceMultiplier;

        // 2. Only hard-cap the speed if they somehow exceed the FASTEST possible speed
        if (currentSpeed > absoluteMaxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * absoluteMaxSpeed;
            currentSpeed = absoluteMaxSpeed;
        }

        // 3. Gliding redirection
        if (currentSpeed > 0.1f)
        {
            Vector2 targetVelocityDirection = currentAimDirection * currentSpeed;
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVelocityDirection, glideSteering * Time.fixedDeltaTime).normalized * currentSpeed;
        }

        HandleMomentumAndDrag(currentSpeed);
    }

    private void HandleMomentumAndDrag(float currentSpeed)
    {
        float angleToAim = Vector2.Angle(rb.linearVelocity, currentAimDirection);
        bool isTurningSharply = angleToAim > sharpTurnAngle;
        bool isBraking = brakeAction.IsPressed();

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

        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 targetDirection = (mousePos - screenCenter).normalized;

        if (targetDirection.sqrMagnitude > 0.01f)
        {
            currentAimDirection = Vector3.Slerp(currentAimDirection, targetDirection, turnSpeed * Time.deltaTime);
        }
    }

    // --- Tilemap Trigger Detection ---
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Environment Physics
        if (collision.CompareTag("Snow")) isInSnow = true;
        if (collision.CompareTag("FastIce")) isInFastIce = true;

        // --- Level Management Triggers ---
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

    private void UpdateColor(Color newColor)
    {
        if (spriteRenderer != null && spriteRenderer.color != newColor)
        {
            spriteRenderer.color = newColor;
        }
    }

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

    private void UpdateAnimator()
    {
        //tell the Animator where the player is looking -> Blend Tree is updated
        PlayerAnimator.SetFloat("lookX", currentAimDirection.x);
        PlayerAnimator.SetFloat("lookY", currentAimDirection.y);
    }
}