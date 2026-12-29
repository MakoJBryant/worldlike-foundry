using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[ExecuteAlways]
public class PixelationController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public RawImage displayRawImage;
    public RenderTexture defaultRenderTexture; // Optional: drag your RT_Pixelated asset here

    [Header("Chunky 5-Step Slider (0 = Extra Crunchy, 4 = Native)")]
    [Range(0, 4)]
    public int pixelLevel = 1; // Starts at 320x180 (your RT_Pixelated baseline)

    [Header("Optional: Keyboard Test Keys ([ and ])")]
    public bool allowHotkeyTesting = true;

    private int lastAppliedLevel = -1;
    private RenderTexture activeRT;

    // 16:9 presets + Native
    private readonly Vector2Int[] presets = new Vector2Int[]
    {
        new Vector2Int(240, 135),  // 0: Crunchy
        new Vector2Int(320, 180),  // 1: Retro
        new Vector2Int(480, 270),  // 2: Balanced
        new Vector2Int(640, 360),  // 3: Crisp
        new Vector2Int(0, 0)       // 4: Native
    };

    void Start()
    {
        if (Application.isPlaying)
        {
            ApplyPixelLevel(pixelLevel);
        }
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        // Keep the Game View preview in sync while dragging the slider in Edit Mode
        if (!Application.isPlaying && isActiveAndEnabled)
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && !Application.isPlaying)
                {
                    ApplyPixelLevel(pixelLevel);
                }
            };
        }
#endif
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        // Re-apply automatically if you drag the slider in the Inspector during Play Mode
        if (pixelLevel != lastAppliedLevel)
        {
            ApplyPixelLevel(pixelLevel);
        }

        // Optional quick test hotkeys: [ lowers resolution, ] raises it
        if (allowHotkeyTesting && Keyboard.current != null)
        {
            if (Keyboard.current.leftBracketKey.wasPressedThisFrame)
                SetPixelLevel(pixelLevel - 1);
            if (Keyboard.current.rightBracketKey.wasPressedThisFrame)
                SetPixelLevel(pixelLevel + 1);
        }
    }

    public void SetPixelLevel(int level)
    {
        pixelLevel = Mathf.Clamp(level, 0, presets.Length - 1);
        ApplyPixelLevel(pixelLevel);
    }

    // Hook a Unity UI Slider (Whole Numbers checked, Min 0, Max 4) directly to this
    public void SetPixelLevelFromSlider(float value)
    {
        SetPixelLevel(Mathf.RoundToInt(value));
    }

    void ApplyPixelLevel(int level)
    {
        if (mainCamera == null || displayRawImage == null) return;

        lastAppliedLevel = level;
        Vector2Int target = presets[Mathf.Clamp(level, 0, presets.Length - 1)];

        // Clean up any temporary RenderTexture we created
        ReleaseTempRT();

        // Option 4: Native Unity Resolution (bypass RenderTexture entirely)
        if (target.x == 0 || target.y == 0)
        {
            mainCamera.targetTexture = null;
            displayRawImage.gameObject.SetActive(false);
            return;
        }

        // If at baseline (320x180) and you assigned RT_Pixelated, reuse it cleanly
        if (defaultRenderTexture != null &&
            target.x == defaultRenderTexture.width &&
            target.y == defaultRenderTexture.height)
        {
            mainCamera.targetTexture = defaultRenderTexture;
            displayRawImage.texture = defaultRenderTexture;
            displayRawImage.gameObject.SetActive(true);
            return;
        }

        // Build crisp Point-filtered RenderTexture for the other options
        activeRT = new RenderTexture(target.x, target.y, 24, RenderTextureFormat.Default);
        activeRT.filterMode = FilterMode.Point;
        activeRT.Create();

        mainCamera.targetTexture = activeRT;
        displayRawImage.texture = activeRT;
        displayRawImage.gameObject.SetActive(true);
    }

    void ReleaseTempRT()
    {
        if (activeRT != null)
        {
            if (mainCamera != null && mainCamera.targetTexture == activeRT)
                mainCamera.targetTexture = null;
            if (displayRawImage != null && displayRawImage.texture == activeRT)
                displayRawImage.texture = null;

            activeRT.Release();
            if (Application.isPlaying)
                Destroy(activeRT);
            else
                DestroyImmediate(activeRT);

            activeRT = null;
        }
    }

    void OnDisable()
    {
        // Restore your original RT_Pixelated asset when disabled or exiting Play Mode
        if (mainCamera != null && defaultRenderTexture != null && mainCamera.targetTexture == activeRT)
        {
            mainCamera.targetTexture = defaultRenderTexture;
        }
        if (displayRawImage != null && defaultRenderTexture != null && displayRawImage.texture == activeRT)
        {
            displayRawImage.texture = defaultRenderTexture;
            displayRawImage.gameObject.SetActive(true);
        }

        ReleaseTempRT();
    }
}