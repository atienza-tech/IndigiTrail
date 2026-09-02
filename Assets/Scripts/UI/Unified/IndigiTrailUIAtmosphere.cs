using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds a soft, animated fog layer to a UI panel. The texture is generated once at runtime,
/// shared by every panel, and moved only by changing UV coordinates, which keeps it WebGL-friendly.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailUIAtmosphere : MonoBehaviour
{
    private static Texture2D sharedFogTexture;

    private RawImage slowFog;
    private RawImage counterFog;
    private float seedOffset;

    private void Awake()
    {
        EnsureLayers();
    }

    private void OnEnable()
    {
        EnsureLayers();
    }

    private void Update()
    {
        if (slowFog == null || counterFog == null) return;

        float time = Time.unscaledTime + seedOffset;
        slowFog.uvRect = new Rect(time * 0.0035f, time * 0.0014f, 1.18f, 1.18f);
        counterFog.uvRect = new Rect(0.32f - time * 0.0022f, 0.18f + time * 0.0011f, 1.32f, 1.32f);

        float breath = 0.5f + 0.5f * Mathf.Sin(time * 0.34f);
        slowFog.color = new Color(0.34f, 0.43f, 0.46f, Mathf.Lerp(0.055f, 0.095f, breath));
        counterFog.color = new Color(0.46f, 0.50f, 0.50f, Mathf.Lerp(0.018f, 0.038f, 1f - breath));
    }

    private void EnsureLayers()
    {
        if (sharedFogTexture == null) sharedFogTexture = BuildFogTexture();
        seedOffset = Mathf.Abs(gameObject.GetInstanceID() % 997) * 0.031f;

        slowFog = FindOrCreateLayer("IndigiTrail Slow Fog");
        counterFog = FindOrCreateLayer("IndigiTrail Counter Fog");
        slowFog.transform.SetAsFirstSibling();
        counterFog.transform.SetSiblingIndex(1);
    }

    private RawImage FindOrCreateLayer(string layerName)
    {
        Transform existing = transform.Find(layerName);
        RawImage image;

        if (existing != null)
        {
            image = existing.GetComponent<RawImage>();
        }
        else
        {
            GameObject layer = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            layer.transform.SetParent(transform, false);
            image = layer.GetComponent<RawImage>();
        }

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        image.texture = sharedFogTexture;
        image.raycastTarget = false;
        image.maskable = true;
        return image;
    }

    private static Texture2D BuildFogTexture()
    {
        const int size = 192;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "IndigiTrail Procedural UI Fog",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = x / (float)size;
                float ny = y / (float)size;
                float noise = 0f;
                float amplitude = 0.58f;
                float frequency = 1.35f;
                float total = 0f;

                for (int octave = 0; octave < 4; octave++)
                {
                    noise += Mathf.PerlinNoise(nx * frequency + 17.2f, ny * frequency + 41.7f) * amplitude;
                    total += amplitude;
                    amplitude *= 0.5f;
                    frequency *= 2.03f;
                }

                noise = Mathf.Clamp01((noise / total - 0.38f) * 1.55f);
                noise = noise * noise * (3f - 2f * noise);
                byte alpha = (byte)Mathf.RoundToInt(noise * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
