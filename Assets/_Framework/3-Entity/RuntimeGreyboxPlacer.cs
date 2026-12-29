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

    [Header("Crosshair & Aim")]
    public bool showCrosshair = true;
    public Color crosshairColor = Color.white;
    public float crosshairSize = 10f;
    [Range(0.5f, 0.85f)]
    public float crosshairHeight = 0.62f; // 0.5 = dead center, 0.62 = cleanly above player's head

    [Header("Ghost Preview")]
    public bool showGhostPreview = true;
    public Color ghostColor = new Color(0f, 1f, 0.6f, 1f);
    private GameObject ghostObj;

    void Start()
    {
        if (showGhostPreview)
            CreateGhost();
    }

    void CreateGhost()
    {
        ghostObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ghostObj.name = "Greybox_GhostPreview";
        // Remove collider so our own raycast doesn't hit the ghost
        Destroy(ghostObj.GetComponent<Collider>());

        Renderer r = ghostObj.GetComponent<Renderer>();
        if (r != null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader != null)
            {
                Material mat = new Material(unlitShader);
                mat.color = ghostColor;
                r.material = mat;
            }
            else
            {
                r.material.color = ghostColor;
            }
        }
        ghostObj.SetActive(false);
    }

    void Update()
    {
        bool hasHit = TryGetTargetHit(out RaycastHit hit);

        // Update ghost preview position/rotation every frame
        if (ghostObj != null)
        {
            if (hasHit && showGhostPreview)
            {
                ghostObj.SetActive(true);
                ghostObj.transform.localScale = defaultScale;
                GetPlacementTransform(hit, out Vector3 pos, out Quaternion rot);
                ghostObj.transform.position = pos;
                ghostObj.transform.rotation = rot;
            }
            else
            {
                ghostObj.SetActive(false);
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && hasHit)
        {
            PlaceBlock(hit);
        }
        if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && hasHit)
        {
            DeleteBlock(hit);
        }
    }

    void GetPlacementTransform(RaycastHit hit, out Vector3 position, out Quaternion rotation)
    {
        Vector3 center = planetCenter != null ? planetCenter.position : Vector3.zero;
        Vector3 radialUp = (hit.point - center).normalized;

        Vector3 forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, radialUp).normalized;
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.ProjectOnPlane(playerCamera.transform.up, radialUp).normalized;

        position = hit.point;
        rotation = Quaternion.LookRotation(forward, radialUp);
    }

    bool TryGetTargetHit(out RaycastHit validHit)
    {
        validHit = default;
        if (playerCamera == null) return false;

        // Viewport coordinates (0 to 1) work cleanly with pixelation shaders & RenderTextures
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, crosshairHeight, 0f));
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

    void PlaceBlock(RaycastHit hit)
    {
        GameObject obj = prefabToPlace != null
            ? Instantiate(prefabToPlace)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);

        obj.transform.localScale = defaultScale;
        GetPlacementTransform(hit, out Vector3 pos, out Quaternion rot);
        obj.transform.position = pos;
        obj.transform.rotation = rot;

        if (greyboxParent != null)
            obj.transform.SetParent(greyboxParent);
    }

    void DeleteBlock(RaycastHit hit)
    {
        if (greyboxParent != null && hit.transform.IsChildOf(greyboxParent))
        {
            Destroy(hit.transform.gameObject);
        }
    }

    void OnGUI()
    {
        if (!showCrosshair) return;

        // In OnGUI, Y=0 is the TOP of the screen (opposite of ViewportPointToRay)
        float x = Screen.width * 0.5f;
        float y = Screen.height * (1f - crosshairHeight);
        float half = crosshairSize * 0.5f;
        float thickness = 2f;

        Color prevColor = GUI.color;
        GUI.color = crosshairColor;

        GUI.DrawTexture(new Rect(x - half, y - thickness * 0.5f, crosshairSize, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - thickness * 0.5f, y - half, thickness, crosshairSize), Texture2D.whiteTexture);

        GUI.color = prevColor;
    }
}