using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RuntimeGreyboxPlacer : MonoBehaviour
{
    public Camera playerCamera;
    public Transform planetCenter; // Drag your Planet object here (defaults to 0,0,0 if empty)
    public Transform greyboxParent;
    public float maxPlaceDistance = 100f;

    [Header("Crosshair & Aim")]
    public bool showCrosshair = true;
    public Color crosshairColor = Color.white;
    public float crosshairSize = 10f;
    [Range(0.5f, 0.85f)]
    public float crosshairHeight = 0.62f;

    [Header("Ghost Preview")]
    public bool showGhostPreview = true;
    public Color placeColor = new Color(0f, 1f, 0.6f, 1f);
    public Color deleteColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Header("Presets (Keys 1-4)")]
    public int activePreset = 0;
    private bool deleteMode = false;

    private GameObject ghostObj;
    private Renderer ghostRenderer;
    private PrimitiveType currentShape = PrimitiveType.Cube;
    private Vector3 currentScale = new Vector3(4f, 4f, 4f);
    private Stack<GameObject> undoStack = new Stack<GameObject>();

    void Start()
    {
        ApplyPreset(0);
    }

    void ApplyPreset(int index)
    {
        activePreset = index;
        deleteMode = false;

        switch (index)
        {
            case 0: // 1: Standard Block
                currentShape = PrimitiveType.Cube;
                currentScale = new Vector3(4f, 4f, 4f);
                break;
            case 1: // 2: Flat Slab (roads, terraces, docks)
                currentShape = PrimitiveType.Cube;
                currentScale = new Vector3(6f, 0.8f, 6f);
                break;
            case 2: // 3: Tall Building / Wall Block
                currentShape = PrimitiveType.Cube;
                currentScale = new Vector3(6f, 8f, 6f);
                break;
            case 3: // 4: Tree / Pillar Marker
                currentShape = PrimitiveType.Cylinder;
                currentScale = new Vector3(2.5f, 5f, 2.5f);
                break;
        }

        RebuildGhost();
    }

    void RebuildGhost()
    {
        if (ghostObj != null)
            Destroy(ghostObj);

        if (!showGhostPreview) return;

        ghostObj = GameObject.CreatePrimitive(currentShape);
        ghostObj.name = "Greybox_GhostPreview";
        Destroy(ghostObj.GetComponent<Collider>());

        ghostRenderer = ghostObj.GetComponent<Renderer>();
        if (ghostRenderer != null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader != null)
                ghostRenderer.material = new Material(unlitShader);
            ghostRenderer.material.color = deleteMode ? deleteColor : placeColor;
        }
        ghostObj.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) ApplyPreset(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) ApplyPreset(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) ApplyPreset(2);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) ApplyPreset(3);

            // Toggle Delete Mode with Tab or X
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame)
            {
                deleteMode = !deleteMode;
            }

            // Quick Undo last placed block with Z
            if (Keyboard.current.zKey.wasPressedThisFrame)
            {
                UndoLast();
            }
        }

        // Right-click also toggles Delete Mode quickly
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            deleteMode = !deleteMode;
        }

        bool hasHit = TryGetTargetHit(out RaycastHit hit);
        bool aimingAtGreybox = hasHit && greyboxParent != null && hit.transform.IsChildOf(greyboxParent);

        // Update ghost preview
        if (ghostObj != null)
        {
            if (hasHit && showGhostPreview)
            {
                ghostObj.SetActive(true);

                if (deleteMode)
                {
                    // Snap red ghost over the existing greybox block we're about to delete
                    if (aimingAtGreybox)
                    {
                        ghostObj.transform.position = hit.transform.position;
                        ghostObj.transform.rotation = hit.transform.rotation;
                        ghostObj.transform.localScale = hit.transform.localScale * 1.05f;
                    }
                    else
                    {
                        ghostObj.SetActive(false);
                    }
                }
                else
                {
                    ghostObj.transform.localScale = currentScale;
                    GetPlacementTransform(hit, out Vector3 pos, out Quaternion rot);
                    ghostObj.transform.position = pos;
                    ghostObj.transform.rotation = rot;
                }

                if (ghostRenderer != null)
                    ghostRenderer.material.color = deleteMode ? deleteColor : placeColor;
            }
            else
            {
                ghostObj.SetActive(false);
            }
        }

        // Left-click: Place OR Delete depending on mode
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && hasHit)
        {
            if (deleteMode)
            {
                if (aimingAtGreybox)
                    DeleteBlock(hit);
            }
            else
            {
                PlaceBlock(hit);
            }
        }

        // Backspace always deletes what you're aiming at regardless of mode
        if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame && aimingAtGreybox)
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
        GameObject obj = GameObject.CreatePrimitive(currentShape);
        obj.transform.localScale = currentScale;
        GetPlacementTransform(hit, out Vector3 pos, out Quaternion rot);
        obj.transform.position = pos;
        obj.transform.rotation = rot;

        if (greyboxParent != null)
            obj.transform.SetParent(greyboxParent);

        undoStack.Push(obj);
    }

    void DeleteBlock(RaycastHit hit)
    {
        Destroy(hit.transform.gameObject);
    }

    void UndoLast()
    {
        while (undoStack.Count > 0)
        {
            GameObject last = undoStack.Pop();
            if (last != null)
            {
                Destroy(last);
                break;
            }
        }
    }

    void OnGUI()
    {
        if (!showCrosshair) return;

        float x = Screen.width * 0.5f;
        float y = Screen.height * (1f - crosshairHeight);
        float half = crosshairSize * 0.5f;
        float thickness = 2f;

        Color prevColor = GUI.color;
        GUI.color = deleteMode ? deleteColor : crosshairColor;

        GUI.DrawTexture(new Rect(x - half, y - thickness * 0.5f, crosshairSize, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - thickness * 0.5f, y - half, thickness, crosshairSize), Texture2D.whiteTexture);

        // Tiny mode label in bottom-left corner so you always know what you have equipped
        GUI.color = Color.white;
        string modeLabel = deleteMode ? "MODE: DELETE (Red)" : $"MODE: PLACE [{activePreset + 1}]";
        GUI.Label(new Rect(16, Screen.height - 32, 260, 24), modeLabel);

        GUI.color = prevColor;
    }
}