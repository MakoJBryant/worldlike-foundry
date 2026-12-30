#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class PlanetVertexColorBaker : EditorWindow
{
    private MeshFilter targetMeshFilter;
    private MeshFilter oceanMeshFilter; // Optional: drag Ocean_Planet_Large here!
    [Range(0f, 1f)]
    private float seaLevelNormalized = 0.6f;

    [Header("Height Thresholds (as % of terrain height above ocean)")]
    [Range(0f, 0.25f)] private float beachRange = 0.04f;
    [Range(0.2f, 1f)] private float peakStart = 0.60f;

    [Header("Slope Thresholds (0 = vertical cliff, 1 = flat ground)")]
    private float cliffThreshold = 0.72f;
    private float cliffBlend = 0.10f;

    [Header("Colors")]
    private Color oceanFloorColor = new Color(0.28f, 0.34f, 0.38f);
    private Color sandColor = new Color(0.84f, 0.76f, 0.56f);
    private Color grassLowColor = new Color(0.32f, 0.58f, 0.24f);
    private Color grassHighColor = new Color(0.45f, 0.64f, 0.27f);
    private Color cliffRockColor = new Color(0.40f, 0.39f, 0.43f);
    private Color peakColor = new Color(0.62f, 0.60f, 0.56f);

    [Header("Dappled Grass Noise")]
    private float noiseScale = 0.04f;

    [MenuItem("Tools/Mundi/Planet Vertex Color Baker")]
    public static void OpenWindow()
    {
        GetWindow<PlanetVertexColorBaker>("Planet Color Baker");
    }

    private void OnGUI()
    {
        GUILayout.Label("1. Target Terrain", EditorStyles.boldLabel);
        targetMeshFilter = (MeshFilter)EditorGUILayout.ObjectField(
            "Terrain MeshFilter", targetMeshFilter, typeof(MeshFilter), true);

        oceanMeshFilter = (MeshFilter)EditorGUILayout.ObjectField(
            "Ocean MeshFilter (Auto Radius)", oceanMeshFilter, typeof(MeshFilter), true);

        if (oceanMeshFilter == null)
        {
            seaLevelNormalized = EditorGUILayout.Slider("Sea Level (0-1 Fallback)", seaLevelNormalized, 0f, 1f);
        }

        EditorGUILayout.Space();
        GUILayout.Label("2. Height & Slope Settings", EditorStyles.boldLabel);
        beachRange = EditorGUILayout.Slider("Beach Band Width", beachRange, 0.01f, 0.25f);
        peakStart = EditorGUILayout.Slider("Peak Start Height", peakStart, 0.2f, 1.0f);
        cliffThreshold = EditorGUILayout.Slider("Cliff Flatness Cutoff", cliffThreshold, 0.0f, 1.0f);
        cliffBlend = EditorGUILayout.Slider("Cliff Edge Softness", cliffBlend, 0.01f, 0.3f);
        noiseScale = EditorGUILayout.Slider("Grass Dapple Scale", noiseScale, 0.005f, 0.2f);

        EditorGUILayout.Space();
        GUILayout.Label("3. Palette", EditorStyles.boldLabel);
        oceanFloorColor = EditorGUILayout.ColorField("Ocean Floor", oceanFloorColor);
        sandColor = EditorGUILayout.ColorField("Beach Sand", sandColor);
        grassLowColor = EditorGUILayout.ColorField("Grass (Main)", grassLowColor);
        grassHighColor = EditorGUILayout.ColorField("Grass (Warm Dapple)", grassHighColor);
        cliffRockColor = EditorGUILayout.ColorField("Cliff Rock", cliffRockColor);
        peakColor = EditorGUILayout.ColorField("High Peaks", peakColor);

        EditorGUILayout.Space(12);

        GUI.enabled = targetMeshFilter != null && targetMeshFilter.sharedMesh != null;
        if (GUILayout.Button("Bake Colors (Creates Safe Clone)", GUILayout.Height(34)))
        {
            BakeColors();
        }
        if (GUILayout.Button("Reset Colors to White (Preview Only)", GUILayout.Height(24)))
        {
            ClearColors();
        }
        GUI.enabled = true;
    }

    private void BakeColors()
    {
        Mesh sourceMesh = targetMeshFilter.sharedMesh;
        Mesh cloneMesh = Instantiate(sourceMesh);
        cloneMesh.name = sourceMesh.name.Replace("_Colored", "") + "_Colored";

        Vector3[] verts = cloneMesh.vertices;
        Vector3[] normals = cloneMesh.normals;
        Color[] colors = new Color[verts.Length];

        // 1. Measure terrain min/max radius automatically
        float minDist = float.MaxValue;
        float maxDist = float.MinValue;
        for (int i = 0; i < verts.Length; i++)
        {
            float d = verts[i].magnitude;
            if (d < minDist) minDist = d;
            if (d > maxDist) maxDist = d;
        }

        // 2. Determine ocean radius either directly from Ocean_Planet_Large or from the 0.6 slider
        float oceanRadius;
        if (oceanMeshFilter != null && oceanMeshFilter.sharedMesh != null)
        {
            // Account for any scale difference between Ocean and Terrain GameObjects
            Vector3 sampleWorld = oceanMeshFilter.transform.TransformPoint(oceanMeshFilter.sharedMesh.vertices[0]);
            Vector3 terrainCenter = targetMeshFilter.transform.position;
            oceanRadius = Vector3.Distance(sampleWorld, terrainCenter) / targetMeshFilter.transform.lossyScale.x;
        }
        else
        {
            oceanRadius = Mathf.Lerp(minDist, maxDist, seaLevelNormalized);
        }

        float landHeightSpan = Mathf.Max(0.001f, maxDist - oceanRadius);

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            float dist = v.magnitude;
            float height01 = (dist - oceanRadius) / landHeightSpan; // 0 at waterline, 1 at highest peak

            Vector3 radialUp = dist > 0.0001f ? v / dist : Vector3.up;
            float flatness = Vector3.Dot(normals[i].normalized, radialUp);

            Color c;
            if (height01 < -0.02f)
            {
                c = oceanFloorColor;
            }
            else if (height01 < beachRange)
            {
                float t = Mathf.InverseLerp(-0.02f, beachRange, height01);
                c = Color.Lerp(sandColor, grassLowColor, t * t);
            }
            else
            {
                float n = Mathf.PerlinNoise(v.x * noiseScale + v.y * noiseScale * 0.5f,
                                            v.z * noiseScale + v.y * noiseScale * 0.5f);
                c = Color.Lerp(grassLowColor, grassHighColor, n);

                if (height01 > peakStart)
                {
                    float peakT = Mathf.InverseLerp(peakStart, 1f, height01);
                    c = Color.Lerp(c, peakColor, peakT);
                }
            }

            float cliffFactor = Mathf.InverseLerp(cliffThreshold + cliffBlend, cliffThreshold - cliffBlend, flatness);
            c = Color.Lerp(c, cliffRockColor, cliffFactor);

            colors[i] = c;
        }

        cloneMesh.colors = colors;

        string dir = "Assets/_Game/Meshes";
        if (!AssetDatabase.IsValidFolder(dir)) dir = "Assets";
        string savePath = $"{dir}/{cloneMesh.name}.asset";
        AssetDatabase.CreateAsset(cloneMesh, AssetDatabase.GenerateUniqueAssetPath(savePath));
        AssetDatabase.SaveAssets();

        Undo.RecordObject(targetMeshFilter, "Assign Colored Planet Mesh");
        targetMeshFilter.sharedMesh = cloneMesh;

        Debug.Log($"Baked vertex colors (detected oceanRadius={oceanRadius:F2}, terrain range={minDist:F2}..{maxDist:F2}): {savePath}");
    }

    private void ClearColors()
    {
        Mesh m = targetMeshFilter.sharedMesh;
        Color[] white = new Color[m.vertexCount];
        for (int i = 0; i < white.Length; i++) white[i] = Color.white;
        m.colors = white;
        SceneView.RepaintAll();
    }
}
#endif