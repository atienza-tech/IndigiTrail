using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Captures the last gameplay frame when pause opens, downsamples it, and applies a small
/// nine-tap blur. It runs only on pause transitions and does no per-frame rendering work.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailPauseBlur : MonoBehaviour
{
    private RawImage backdrop;
    private Material blurMaterial;
    private RenderTexture capturedFrame;

    public void Initialize()
    {
        if (backdrop != null) return;

        GameObject imageObject = new GameObject(
            "IndigiTrail Blurred Gameplay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage));
        imageObject.transform.SetParent(transform, false);
        backdrop = imageObject.GetComponent<RawImage>();
        RectTransform rect = backdrop.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        backdrop.raycastTarget = false;

        Shader shader = Shader.Find("Hidden/IndigiTrail/UIBlur");
        if (shader != null)
        {
            blurMaterial = new Material(shader) { name = "IndigiTrail Pause Blur (Runtime)" };
            blurMaterial.hideFlags = HideFlags.HideAndDontSave;
            backdrop.material = blurMaterial;
        }
        backdrop.gameObject.SetActive(false);
    }

    public void CaptureCurrentFrame()
    {
        Initialize();
        ReleaseCapture();

        Texture2D screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        if (screenshot == null) return;

        int width = Mathf.Max(2, screenshot.width / 2);
        int height = Mathf.Max(2, screenshot.height / 2);
        capturedFrame = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
            name = "IndigiTrail Paused Frame",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        capturedFrame.Create();
        Graphics.Blit(screenshot, capturedFrame);
        Destroy(screenshot);

        if (blurMaterial != null)
            blurMaterial.SetFloat("_BlurStrength", IndigiTrailUITheme.PauseBlurStrength);

        backdrop.texture = capturedFrame;
        float opacity = IndigiTrailUITheme.PauseBackdropOpacity;
        backdrop.color = new Color(0.72f, 0.78f, 0.79f, opacity);
        backdrop.gameObject.SetActive(true);
        backdrop.transform.SetAsFirstSibling();
    }

    public void ReleaseCapture()
    {
        if (backdrop != null)
        {
            backdrop.texture = null;
            backdrop.gameObject.SetActive(false);
        }
        if (capturedFrame != null)
        {
            capturedFrame.Release();
            Destroy(capturedFrame);
            capturedFrame = null;
        }
    }

    private void OnDestroy()
    {
        ReleaseCapture();
        if (blurMaterial != null) Destroy(blurMaterial);
    }
}
