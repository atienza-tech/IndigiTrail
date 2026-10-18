using UnityEngine;

[DisallowMultipleComponent]
public class TermCardGlow : MonoBehaviour
{
    [Header("Glow")]
    [Tooltip("HDR glow color. Use the color picker in the Inspector.")]
    [ColorUsage(false, true)]
    [SerializeField] private Color glowColor = new Color(0.25f, 1.0f, 0.55f, 1f);

    [Tooltip("Emission strength. Keep this low for a subtle glow.")]
    [Min(0f)]
    [SerializeField] private float glowIntensity = 1.25f;

    [Header("Optional Pulse")]
    [SerializeField] private bool pulseGlow = true;

    [Min(0f)]
    [SerializeField] private float pulseAmount = 0.20f;

    [Min(0.01f)]
    [SerializeField] private float pulseSpeed = 1.4f;

    [Header("Renderers")]
    [Tooltip("Automatically includes MeshRenderers/SkinnedMeshRenderers under this Term Card.")]
    [SerializeField] private bool includeChildren = true;

    private Renderer[] targetRenderers;
    private Material[][] runtimeMaterials;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        CacheAndCloneMaterials();
        ApplyGlow(glowIntensity);
    }

    private void Update()
    {
        if (!pulseGlow)
            return;

        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        float intensity = glowIntensity + (pulse * pulseAmount);

        ApplyGlow(intensity);
    }

    private void OnValidate()
    {
        glowIntensity = Mathf.Max(0f, glowIntensity);
        pulseAmount = Mathf.Max(0f, pulseAmount);
        pulseSpeed = Mathf.Max(0.01f, pulseSpeed);

        if (Application.isPlaying && runtimeMaterials != null)
            ApplyGlow(glowIntensity);
    }

    private void CacheAndCloneMaterials()
    {
        targetRenderers = includeChildren
            ? GetComponentsInChildren<Renderer>(true)
            : GetComponents<Renderer>();

        runtimeMaterials = new Material[targetRenderers.Length][];

        for (int r = 0; r < targetRenderers.Length; r++)
        {
            Material[] source = targetRenderers[r].sharedMaterials;
            Material[] copies = new Material[source.Length];

            for (int m = 0; m < source.Length; m++)
            {
                if (source[m] == null)
                    continue;

                Material copy = new Material(source[m]);
                copy.name = source[m].name + " (TermCard Glow Instance)";

                if (copy.HasProperty(EmissionColorId))
                    copy.EnableKeyword("_EMISSION");

                copies[m] = copy;
            }

            targetRenderers[r].materials = copies;
            runtimeMaterials[r] = copies;
        }
    }

    private void ApplyGlow(float intensity)
    {
        if (runtimeMaterials == null)
            return;

        Color emission = glowColor * intensity;

        for (int r = 0; r < runtimeMaterials.Length; r++)
        {
            Material[] materials = runtimeMaterials[r];

            if (materials == null)
                continue;

            for (int m = 0; m < materials.Length; m++)
            {
                Material mat = materials[m];

                if (mat == null || !mat.HasProperty(EmissionColorId))
                    continue;

                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emission);
            }
        }
    }

    private void OnDestroy()
    {
        if (runtimeMaterials == null)
            return;

        for (int r = 0; r < runtimeMaterials.Length; r++)
        {
            Material[] materials = runtimeMaterials[r];

            if (materials == null)
                continue;

            for (int m = 0; m < materials.Length; m++)
            {
                if (materials[m] != null)
                    Destroy(materials[m]);
            }
        }
    }

    public void SetGlowColor(Color color)
    {
        glowColor = color;
        ApplyGlow(glowIntensity);
    }

    public void SetGlowIntensity(float intensity)
    {
        glowIntensity = Mathf.Max(0f, intensity);
        ApplyGlow(glowIntensity);
    }
}
