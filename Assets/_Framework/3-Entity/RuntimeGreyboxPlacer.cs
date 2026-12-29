using UnityEngine;
using UnityEngine.InputSystem;

public class RuntimeGreyboxPlacer : MonoBehaviour
{
    public Camera playerCamera;
    public Transform planetCenter; // Drag your Planet object here (defaults to 0,0,0 if empty)
    public Transform greyboxParent;
    public GameObject prefabToPlace; // Optional: leave empty for default cubes
    public float maxPlaceDistance = 100f;
    public Vector3 defaultScale = new Vector3(4f, 4f, 4f);

    [Header("Crosshair")]
    public bool showCrosshair = true;
    public Color crosshairColor = Color.white;
    public float crosshairSize = 10f;

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            PlaceBlock();
        }
        if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
        {
            DeleteBlock();
        }
    }

    bool TryGetTargetHit(out RaycastHit validHit)
    {
        validHit = default;
        if (playerCamera == null) return false;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, maxPlaceDistance);

        float closestDistance = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                validHit = hit;
                found = true;
            }
        }

        return found;
    }

    void PlaceBlock()
    {
        if (!TryGetTargetHit(out RaycastHit hit)) return;

        GameObject obj = prefabToPlace != null
            ? Instantiate(prefabToPlace)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.transform.localScale = defaultScale;

        // Always upright relative to the planet's center (ignores bumpy terrain slopes)
        Vector3 center = planetCenter != null ? planetCenter.position : Vector3.zero;
        Vector3 radialUp = (hit.point - center).normalized;

        // Face the block's forward roughly toward the direction you're looking, projected flat onto the gravity plane
        Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, radialUp).normalized;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.ProjectOnPlane(playerCamera.transform.up, radialUp).normalized;

        obj.transform.rotation = Quaternion.LookRotation(forward, radialUp);

        // Centerpoint right at the raycast hit so you can embed it into slopes for flat terraces
        obj.transform.position = hit.point;

        if (greyboxParent != null)
            obj.transform.SetParent(greyboxParent);
    }

    void DeleteBlock()
    {
        if (!TryGetTargetHit(out RaycastHit hit)) return;

        if (greyboxParent != null && hit.transform.IsChildOf(greyboxParent))
        {
            Destroy(hit.transform.gameObject);
        }
    }

    void OnGUI()
    {
        if (!showCrosshair) return;

        float x = Screen.width * 0.5f;
        float y = Screen.height * 0.5f;
        float half = crosshairSize * 0.5f;
        float thickness = 2f;

        Color prevColor = GUI.color;
        GUI.color = crosshairColor;

        GUI.DrawTexture(new Rect(x - half, y - thickness * 0.5f, crosshairSize, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - thickness * 0.5f, y - half, thickness, crosshairSize), Texture2D.whiteTexture);

        GUI.color = prevColor;
    }
}