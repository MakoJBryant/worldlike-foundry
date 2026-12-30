using UnityEngine;

public class SimpleDayNightSky : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform planetCenter;
    public Transform sun;
    public MeshRenderer atmosphereRenderer;
    public Camera mainCam;

    [Header("Solid Stylized Sky Colors")]
    public Color dayColor = new Color(0.42f, 0.72f, 0.96f, 0.60f);     // Bright blue, lower alpha keeps sun vibrant
    public Color sunsetColor = new Color(0.95f, 0.55f, 0.35f, 0.70f);  // Warm peach/orange
    public Color nightColor = new Color(0.00f, 0.00f, 0.00f, 0.00f);   // Fully clear so stars pop

    [Header("Timing Window (Dot Product)")]
    [Tooltip("When sunset finishes and full night starts (more negative = stays orange longer after sun sets).")]
    [Range(-1f, 0f)]
    public float nightThreshold = -0.75f;

    [Tooltip("When sunrise finishes and full day starts.")]
    [Range(0f, 1f)]
    public float dayThreshold = 0.25f;

    [Header("Star Skybox Material (Optional)")]
    [Tooltip("If using Unity's built-in Skybox material, this fades the stars out in daytime.")]
    public Material starSkyboxMaterial;

    private Material atmosphereMat;

    void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (atmosphereRenderer != null)
            atmosphereMat = atmosphereRenderer.material;
    }

    void Update()
    {
        if (player == null || planetCenter == null || sun == null) return;

        Vector3 localUp = (player.position - planetCenter.position).normalized;
        Vector3 dirToSun = (sun.position - planetCenter.position).normalized;

        // -1 = midnight, 0 = horizon (sunrise/sunset), +1 = high noon
        float sunHeight = Vector3.Dot(localUp, dirToSun);

        Color targetColor;
        float starExposure;

        if (sunHeight >= dayThreshold)
        {
            // Full Day
            targetColor = dayColor;
            starExposure = 0f;
        }
        else if (sunHeight >= nightThreshold)
        {
            // Sunrise / Sunset blend (0 = full night, 1 = full day)
            float t = Mathf.InverseLerp(nightThreshold, dayThreshold, sunHeight);
            if (t < 0.5f)
                targetColor = Color.Lerp(nightColor, sunsetColor, t * 2f);
            else
                targetColor = Color.Lerp(sunsetColor, dayColor, (t - 0.5f) * 2f);

            starExposure = Mathf.Lerp(1f, 0f, t);
        }
        else
        {
            // Full Night
            targetColor = nightColor;
            starExposure = 1f;
        }

        // 1. Update the atmosphere sphere color/alpha
        if (atmosphereMat != null)
        {
            if (atmosphereMat.HasProperty("_BaseColor"))
                atmosphereMat.SetColor("_BaseColor", targetColor);
            else if (atmosphereMat.HasProperty("_Color"))
                atmosphereMat.SetColor("_Color", targetColor);
        }

        // 2. Fade the painted star skybox out during the day
        if (starSkyboxMaterial != null && starSkyboxMaterial.HasProperty("_Exposure"))
        {
            starSkyboxMaterial.SetFloat("_Exposure", starExposure);
        }

        // 3. Fallback: tint the camera background solid color
        Color solidSkyColor = new Color(targetColor.r, targetColor.g, targetColor.b, 1f);
        if (mainCam != null)
        {
            mainCam.backgroundColor = solidSkyColor;
        }

        // 4. Sync built-in scene fog color to match the sky/atmosphere
        RenderSettings.fogColor = solidSkyColor;
    }
}