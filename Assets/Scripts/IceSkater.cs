using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class IceSkater : MonoBehaviour
{
    [Header("Skating Mechanics")]
    public float strideForce = 2f;
    public float maxSpeed = 10f;
    public float turnSpeed = 10f;

    [Header("Ice Physics & Steering")]
    public float iceDrag = 0.5f;
    public float glideSteering = 3f;

    [Header("Advanced: Cruise Control & Braking")]
    [Range(0.5f, 1f)]
    public float cruiseThreshold = 0.9f;
    public float sharpTurnAngle = 50f;
    public float brakeDrag = 3f;

    [Header("Visual Feedback")]
    [Tooltip("Drag your player's SpriteRenderer here.")]
    public SpriteRenderer spriteRenderer;
    public Color normalColor = Color.darkBlue;
    public Color cruiseColor = Color.green;
    public Color sharpTurnColor = new Color(1f, 0.5f, 0f); // Orange
    public Color brakeColor = Color.red;

    private Rigidbody2D rb;

    private enum StrideLeg { None, Left, Right }
    private StrideLeg lastLeg = StrideLeg.None;

    private InputAction leftStrideAction;
    private InputAction rightStrideAction;
    private InputAction brakeAction;

    private Vector2 currentAimDirection = Vector2.up;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.linearDamping = iceDrag;
        rb.freezeRotation = true;

        // If you forgot to assign the SpriteRenderer in the inspector, try to find it automatically
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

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
    public void Start()
    {
        normalColor = Color.darkBlue;
    }

    private void Stride(StrideLeg leg)
    {
        if (leg != lastLeg)
        {
            rb.AddForce(currentAimDirection * strideForce, ForceMode2D.Impulse);
            lastLeg = leg;
        }
    }

    void Update()
    {
        HandleSteering();
    }

    void FixedUpdate()
    {
        float currentSpeed = rb.linearVelocity.magnitude;

        if (currentSpeed > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
            currentSpeed = maxSpeed;
        }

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

        // 1. BRAKING STATE
        if (isBraking)
        {
            rb.linearDamping = brakeDrag;
            UpdateColor(brakeColor);
        }
        // 2. CRUISE CONTROL STATE
        else if (currentSpeed >= (maxSpeed * cruiseThreshold) && !isTurningSharply)
        {
            rb.linearDamping = 0f;

            // FIX: Removed the line that snapped your speed to maxSpeed. 
            // Now you just glide at your current speed (above the threshold) without magically accelerating.

            UpdateColor(cruiseColor);
        }
        // 3. NORMAL SKATING / TURNING STATE
        else
        {
            rb.linearDamping = iceDrag;

            // If we are moving at a decent speed and turning sharply, show the turning color
            if (isTurningSharply && currentSpeed > 2f)
            {
                UpdateColor(sharpTurnColor);
            }
            else
            {
                UpdateColor(normalColor);
            }
        }
    }

    private void HandleSteering()
    {
        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 targetDirection = (mousePos - screenCenter).normalized;

        if (targetDirection.sqrMagnitude > 0.01f)
        {
            currentAimDirection = Vector3.Slerp(currentAimDirection, targetDirection, turnSpeed * Time.deltaTime);
            Debug.DrawRay(transform.position, currentAimDirection * 2f, Color.red);
        }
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
        // 1. Determine our base direction. 
        // If we are moving, base it on our velocity. Otherwise, use our aim direction (or facing direction if in the editor).
        Vector3 baseDirection = transform.up;
        if (Application.isPlaying)
        {
            baseDirection = rb.linearVelocity.sqrMagnitude > 0.1f ? (Vector3)rb.linearVelocity.normalized : (Vector3)currentAimDirection;
        }

        // 2. Draw the "Safe Zone" Arc
        // Calculate the starting edge of the arc by rotating the base direction to the left by the sharpTurnAngle
        Vector3 leftBoundary = Quaternion.Euler(0, 0, -sharpTurnAngle) * baseDirection;

        // Set color to a semi-transparent Orange for the safe zone cone
        UnityEditor.Handles.color = new Color(1f, 0.5f, 0f, 0.15f);

        // Draw the shaded pie slice. (Center, Normal/Z-Axis for 2D, Start Angle, Total Angle, Radius)
        UnityEditor.Handles.DrawSolidArc(transform.position, Vector3.forward, leftBoundary, sharpTurnAngle * 2, 3f);

        // 3. Draw an outline for the arc to make it pop
        UnityEditor.Handles.color = new Color(1f, 0.5f, 0f, 0.8f);
        UnityEditor.Handles.DrawWireArc(transform.position, Vector3.forward, leftBoundary, sharpTurnAngle * 2, 3f);

        // Draw the straight lines making up the edges of the pie slice
        Vector3 rightBoundary = Quaternion.Euler(0, 0, sharpTurnAngle) * baseDirection;
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
        Gizmos.DrawRay(transform.position, leftBoundary * 3f);
        Gizmos.DrawRay(transform.position, rightBoundary * 3f);

        // 4. Draw the actual velocity vector as a bright cyan line so you can see it sitting inside the cone
        if (Application.isPlaying && rb != null && rb.linearVelocity.sqrMagnitude > 0.1f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, rb.linearVelocity.normalized * 3.5f);
        }
    }
}