using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class SphericalFlyMode : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to auto-find PlanetGravity in the scene.")]
    public Transform planetCenter;

    [Header("Double-Tap Toggle")]
    public float doubleTapWindow = 0.3f;

    [Header("Flight Speeds")]
    public float flySpeed = 25f;
    public float sprintMultiplier = 2.5f;
    public float verticalSpeed = 18f;
    public float mouseSensitivity = 0.5f;

    private Rigidbody rb;
    private PlayerController playerController;
    private GravityBody gravityBody;
    private float lastSpaceTime = -1f;
    private bool isFlying = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerController = GetComponent<PlayerController>();
        gravityBody = GetComponent<GravityBody>();

        if (planetCenter == null)
        {
            PlanetGravity pg = Object.FindFirstObjectByType<PlanetGravity>();
            planetCenter = pg != null ? pg.transform : null;
        }
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // Detect double-tap Space to toggle Minecraft-style flight
        if (kb.spaceKey.wasPressedThisFrame)
        {
            if (Time.time - lastSpaceTime <= doubleTapWindow)
            {
                ToggleFlyMode();
                lastSpaceTime = -1f;
            }
            else
            {
                lastSpaceTime = Time.time;
            }
        }

        // Handle left/right yaw look while PlayerController is paused
        if (isFlying && Mouse.current != null)
        {
            float mouseX = Mouse.current.delta.x.ReadValue() * mouseSensitivity;
            transform.Rotate(Vector3.up, mouseX, Space.Self);
        }
    }

    void FixedUpdate()
    {
        if (!isFlying) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        Vector3 center = planetCenter != null ? planetCenter.position : Vector3.zero;
        Vector3 localUp = (transform.position - center).normalized;

        // Keep the player upright relative to the planet curvature
        Quaternion targetRot = Quaternion.FromToRotation(transform.up, localUp) * transform.rotation;
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 12f * Time.fixedDeltaTime);

        // Horizontal movement projected onto the tangent plane of the sphere
        float h = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;

        float v = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;

        Transform cam = Camera.main != null ? Camera.main.transform : transform;
        Vector3 camForward = Vector3.ProjectOnPlane(cam.forward, localUp).normalized;
        Vector3 camRight = Vector3.ProjectOnPlane(cam.right, localUp).normalized;

        Vector3 moveDir = (camForward * v + camRight * h).normalized;
        float speed = kb.leftShiftKey.isPressed ? flySpeed * sprintMultiplier : flySpeed;

        // Vertical movement along local planet normal
        float verticalInput = 0f;
        if (kb.spaceKey.isPressed) verticalInput += 1f;
        if (kb.leftCtrlKey.isPressed || kb.cKey.isPressed) verticalInput -= 1f;

        rb.linearVelocity = (moveDir * speed) + (localUp * (verticalInput * verticalSpeed));
    }

    public void ToggleFlyMode()
    {
        isFlying = !isFlying;
        rb.useGravity = !isFlying;
        rb.linearVelocity = Vector3.zero;

        // Pause normal movement & gravity so they don't fight the hover
        if (playerController != null) playerController.enabled = !isFlying;
        if (gravityBody != null) gravityBody.enabled = !isFlying;

        Debug.Log($"[SphericalFlyMode] Fly mode {(isFlying ? "ENABLED" : "DISABLED")}");
    }
}