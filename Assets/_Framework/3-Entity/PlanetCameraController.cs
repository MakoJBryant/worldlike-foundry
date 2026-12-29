using UnityEngine;
using UnityEngine.InputSystem;

public class PlanetCameraController : MonoBehaviour
{
    [Header("References")]
    public PlayerController player;
    public Transform cameraPivot;
    public Camera cam;

    [Header("Pivot Offset")]
    public float pivotHeightOffset = 1.6f; // Raises pivot to shoulder/head height

    [Header("Pitch")]
    public float mouseSensitivity = 2f;
    public float minPitch = -65f; // Looking straight up at the sky
    public float maxPitch = 75f;  // Looking down at the ground
    public float defaultPitch = 15f; // Slight downward angle on spawn

    [Header("Distance")]
    public float cameraDistance = 6f;
    public float cameraCollisionRadius = 0.3f;
    public LayerMask collisionMask;

    [Header("Smoothing")]
    public float positionSmoothing = 20f;

    private InputSystem_Actions input;
    private float pitch;
    private Vector3 smoothedPivotPosition;

    void Awake()
    {
        input = new InputSystem_Actions();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        pitch = defaultPitch;
    }

    void OnEnable()
    {
        input.Enable();
        if (player != null)
            smoothedPivotPosition = player.transform.position + player.GravityUp * pivotHeightOffset;
    }

    void OnDisable() => input.Disable();

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }
    }

    void LateUpdate()
    {
        if (player == null || cameraPivot == null || cam == null) return;

        // Pitch
        Vector2 lookInput = input.Player.Look.ReadValue<Vector2>();
        pitch -= lookInput.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        // Smooth pivot position raised along the planet's local Up
        Vector3 targetPivotPos = player.transform.position + player.GravityUp * pivotHeightOffset;
        smoothedPivotPosition = Vector3.Lerp(
            smoothedPivotPosition,
            targetPivotPos,
            positionSmoothing * Time.deltaTime);

        cameraPivot.position = smoothedPivotPosition;
        cameraPivot.rotation = player.transform.rotation * Quaternion.Euler(pitch, 0f, 0f);

        // Camera position with collision
        Vector3 desiredPos = cameraPivot.position - cameraPivot.forward * cameraDistance;

        if (Physics.SphereCast(
            cameraPivot.position,
            cameraCollisionRadius,
            -cameraPivot.forward,
            out RaycastHit hit,
            cameraDistance,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            desiredPos = hit.point + hit.normal * cameraCollisionRadius;
        }

        cam.transform.position = desiredPos;
        cam.transform.rotation = cameraPivot.rotation;
    }
}