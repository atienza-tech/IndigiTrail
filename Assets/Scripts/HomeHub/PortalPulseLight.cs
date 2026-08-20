using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public sealed class PortalPulseLight : MonoBehaviour
{
    private static readonly int PrimaryColorId =
        Shader.PropertyToID("_ColorA");

    private static readonly int SecondaryColorId =
        Shader.PropertyToID("_ColorB");

    [Header("Portal Color Matching")]
    [SerializeField] private bool matchPortalColors = true;

    [Tooltip(
        "Found automatically from PortalEnergySurface if empty."
    )]
    [SerializeField] private Renderer portalSurfaceRenderer;

    [SerializeField]
    private Color fallbackColor =
        new Color(0.1f, 0.75f, 1f, 1f);

    [Header("Light Intensity")]
    [Min(0f)]
    [SerializeField] private float minimumIntensity = 1.2f;

    [Min(0f)]
    [SerializeField] private float maximumIntensity = 3.5f;

    [Min(0.1f)]
    [SerializeField] private float lightRange = 5f;

    [Header("Pulse Animation")]
    [Min(0.01f)]
    [SerializeField] private float pulseSpeed = 1.4f;

    [Range(0f, 0.5f)]
    [SerializeField] private float rangePulseAmount = 0.12f;

    [SerializeField] private float phaseOffset = 0f;

    private Light portalLight;
    private Material portalMaterial;

    private void Awake()
    {
        CacheReferences();
        ApplyStaticSettings();
    }

    private void OnEnable()
    {
        CacheReferences();
        ApplyStaticSettings();
    }

    private void Update()
    {
        if (portalLight == null)
            return;

        float pulse = (
            Mathf.Sin(
                Time.time *
                pulseSpeed *
                Mathf.PI *
                2f +
                phaseOffset
            ) + 1f
        ) * 0.5f;

        portalLight.intensity = Mathf.Lerp(
            minimumIntensity,
            maximumIntensity,
            pulse
        );

        float minimumRange =
            lightRange * (1f - rangePulseAmount);

        float maximumRange =
            lightRange * (1f + rangePulseAmount);

        portalLight.range = Mathf.Lerp(
            minimumRange,
            maximumRange,
            pulse
        );

        UpdatePortalColor(pulse);
    }

    private void UpdatePortalColor(float pulse)
    {
        if (!matchPortalColors ||
            portalMaterial == null)
        {
            portalLight.color = fallbackColor;
            return;
        }

        Color primaryColor = fallbackColor;
        Color secondaryColor = fallbackColor;

        if (portalMaterial.HasProperty(PrimaryColorId))
        {
            primaryColor = portalMaterial.GetColor(
                PrimaryColorId
            );
        }

        if (portalMaterial.HasProperty(SecondaryColorId))
        {
            secondaryColor = portalMaterial.GetColor(
                SecondaryColorId
            );
        }
        else
        {
            secondaryColor = primaryColor;
        }

        primaryColor =
            NormalizeHdrColor(primaryColor);

        secondaryColor =
            NormalizeHdrColor(secondaryColor);

        portalLight.color = Color.Lerp(
            secondaryColor,
            primaryColor,
            pulse
        );
    }

    private static Color NormalizeHdrColor(Color color)
    {
        float strongestChannel = Mathf.Max(
            1f,
            color.r,
            color.g,
            color.b
        );

        return new Color(
            Mathf.Clamp01(color.r / strongestChannel),
            Mathf.Clamp01(color.g / strongestChannel),
            Mathf.Clamp01(color.b / strongestChannel),
            1f
        );
    }

    private void CacheReferences()
    {
        if (portalLight == null)
        {
            portalLight = GetComponent<Light>();
        }

        if (portalSurfaceRenderer == null &&
            transform.parent != null)
        {
            Transform surface = transform.parent.Find(
                "PortalEnergySurface"
            );

            if (surface != null)
            {
                portalSurfaceRenderer =
                    surface.GetComponent<Renderer>();
            }
        }

        if (portalSurfaceRenderer != null)
        {
            portalMaterial =
                portalSurfaceRenderer.sharedMaterial;
        }
    }

    private void ApplyStaticSettings()
    {
        if (portalLight == null)
            return;

        portalLight.type = LightType.Point;
        portalLight.range = lightRange;
        portalLight.intensity = minimumIntensity;
        portalLight.shadows = LightShadows.None;

        UpdatePortalColor(0.5f);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        maximumIntensity = Mathf.Max(
            minimumIntensity,
            maximumIntensity
        );

        CacheReferences();
        ApplyStaticSettings();
    }
#endif
}