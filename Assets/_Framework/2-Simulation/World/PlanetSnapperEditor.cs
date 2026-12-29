using UnityEditor;
using UnityEngine;

public static class PlanetSnapperEditor
{
    private const float RaycastStartOffset = 500f;
    private const float RaycastMaxDistance = 2000f;

    // Shortcut: Alt + G (Windows/Linux) or Option + G (Mac)
    [MenuItem("Tools/Mundi/Snap Selected to Planet &g")]
    public static void SnapSelectedToPlanet()
    {
        if (Selection.transforms.Length == 0)
        {
            Debug.LogWarning("[PlanetSnapper] No objects selected.");
            return;
        }

        // Find the planet automatically via PlanetGravity in the scene
        PlanetGravity planet = Object.FindFirstObjectByType<PlanetGravity>();
        Vector3 planetCenter = planet != null ? planet.transform.position : Vector3.zero;

        // Only raycast against the Ground layer if it exists; otherwise hit everything
        int groundLayer = LayerMask.NameToLayer("Ground");
        int layerMask = groundLayer != -1 ? (1 << groundLayer) : Physics.DefaultRaycastLayers;

        int snappedCount = 0;

        foreach (Transform t in Selection.transforms)
        {
            Vector3 directionFromCenter = (t.position - planetCenter).normalized;
            if (directionFromCenter.sqrMagnitude < 0.001f)
                directionFromCenter = Vector3.up;

            // Cast inward from high above the object toward the planet center
            Vector3 rayOrigin = t.position + directionFromCenter * RaycastStartOffset;
            Vector3 rayDir = -directionFromCenter;

            if (Physics.Raycast(rayOrigin, rayDir, out RaycastHit hit, RaycastMaxDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                Undo.RecordObject(t, "Snap to Planet");

                Vector3 surfaceNormal = (hit.point - planetCenter).normalized;

                // Keep the object's current horizontal facing as closely as possible
                Vector3 projectedForward = Vector3.ProjectOnPlane(t.forward, surfaceNormal).normalized;
                if (projectedForward.sqrMagnitude < 0.001f)
                    projectedForward = Vector3.ProjectOnPlane(t.right, surfaceNormal).normalized;

                t.position = hit.point + surfaceNormal * GetPivotToBottomOffset(t);
                t.rotation = Quaternion.LookRotation(projectedForward, surfaceNormal);

                snappedCount++;
            }
            else
            {
                Debug.LogWarning($"[PlanetSnapper] Raycast missed terrain for '{t.name}'. Make sure your planet has a MeshCollider (and is on the 'Ground' layer if you use one).");
            }
        }

        if (snappedCount > 0)
            Debug.Log($"[PlanetSnapper] Snapped {snappedCount} object(s) to the planet surface.");
    }

    // Automatically offsets the object so its bottom rests on the ground instead of clipping halfway in
    private static float GetPivotToBottomOffset(Transform t)
    {
        Renderer rend = t.GetComponentInChildren<Renderer>();
        if (rend == null) return 0f;

        Vector3 up = t.up;
        float bottomProjection = Vector3.Dot(rend.bounds.min - t.position, up);
        return bottomProjection < 0f ? -bottomProjection : 0f;
    }

}