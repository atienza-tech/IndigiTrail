#if UNITY_EDITOR

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HomeHubPortalScreenLabelSetupEditor
{
    private const string CanvasName = "PortalScreenLabelsCanvas";
    private const string AnchorName = "LabelAnchor";

    [MenuItem(
        "Tools/IndigiTrail/Convert Portal Labels to Screen Space"
    )]
    public static void ConvertLabels()
    {
        HomeHubPortal[] portals =
            Object.FindObjectsByType<HomeHubPortal>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        if (portals.Length == 0)
        {
            Debug.LogWarning(
                "[IndigiTrail] No HomeHubPortal components found."
            );
            return;
        }

        Canvas labelCanvas = FindOrCreateCanvas();

        foreach (HomeHubPortal portal in portals)
        {
            ConvertPortalLabel(portal, labelCanvas);
        }

        EditorSceneManager.MarkSceneDirty(
            portals[0].gameObject.scene
        );

        Selection.activeGameObject = labelCanvas.gameObject;

        Debug.Log(
            $"[IndigiTrail] Converted {portals.Length} portal " +
            "labels to straight screen-space labels."
        );
    }

    private static Canvas FindOrCreateCanvas()
    {
        GameObject canvasObject =
            GameObject.Find(CanvasName);

        if (canvasObject == null)
        {
            canvasObject = new GameObject(
                CanvasName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler)
            );

            Undo.RegisterCreatedObjectUndo(
                canvasObject,
                "Create Portal Labels Canvas"
            );
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        CanvasScaler scaler =
            canvasObject.GetComponent<CanvasScaler>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;

        EditorUtility.SetDirty(canvas);
        EditorUtility.SetDirty(scaler);

        return canvas;
    }

    private static void ConvertPortalLabel(
        HomeHubPortal portal,
        Canvas canvas
    )
    {
        SerializedObject portalSerialized =
            new SerializedObject(portal);

        string displayName = portalSerialized
            .FindProperty("displayName")
            .stringValue;

        Transform anchor = FindOrCreateAnchor(portal);
        DisableOldWorldLabel(anchor);

        string screenLabelName =
            $"ScreenLabel_{portal.gameObject.name}";

        Transform existingLabel =
            canvas.transform.Find(screenLabelName);

        GameObject labelObject;
        bool isNewLabel = existingLabel == null;

        if (isNewLabel)
        {
            labelObject = new GameObject(
                screenLabelName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)
            );

            Undo.RegisterCreatedObjectUndo(
                labelObject,
                "Create Portal Screen Label"
            );

            Undo.SetTransformParent(
                labelObject.transform,
                canvas.transform,
                "Parent Portal Screen Label"
            );
        }
        else
        {
            labelObject = existingLabel.gameObject;
        }

        RectTransform labelRect =
            labelObject.GetComponent<RectTransform>();

        TextMeshProUGUI labelText =
            labelObject.GetComponent<TextMeshProUGUI>();

        PortalScreenLabel screenLabel =
            labelObject.GetComponent<PortalScreenLabel>();

        if (screenLabel == null)
        {
            screenLabel =
                Undo.AddComponent<PortalScreenLabel>(
                    labelObject
                );
        }

        if (isNewLabel)
        {
            ConfigureNewLabel(labelRect, labelText);
        }

        labelText.text = displayName;
        labelText.raycastTarget = false;
        labelText.richText = true;

        SerializedObject screenLabelSerialized =
            new SerializedObject(screenLabel);

        screenLabelSerialized
            .FindProperty("worldTarget")
            .objectReferenceValue = anchor;

        screenLabelSerialized
            .FindProperty("targetCanvas")
            .objectReferenceValue = canvas;

        Camera mainCamera = Camera.main;

        if (mainCamera != null)
        {
            screenLabelSerialized
                .FindProperty("targetCamera")
                .objectReferenceValue = mainCamera;
        }

        screenLabelSerialized.ApplyModifiedProperties();

        // Assign the new UI text to the portal state component.
        portalSerialized
            .FindProperty("floatingNameText")
            .objectReferenceValue = labelText;

        portalSerialized.ApplyModifiedProperties();

        EditorUtility.SetDirty(labelObject);
        EditorUtility.SetDirty(portal);
    }

    private static Transform FindOrCreateAnchor(
        HomeHubPortal portal
    )
    {
        Transform anchor =
            portal.transform.Find(AnchorName);

        if (anchor != null)
            return anchor;

        // Reuse the old automatically created 3D label position.
        Transform oldLabel =
            portal.transform.Find("FloatingName");

        if (oldLabel != null)
        {
            Undo.RecordObject(
                oldLabel.gameObject,
                "Rename Portal Label Anchor"
            );

            oldLabel.name = AnchorName;
            return oldLabel;
        }

        GameObject anchorObject =
            new GameObject(AnchorName);

        Undo.RegisterCreatedObjectUndo(
            anchorObject,
            "Create Portal Label Anchor"
        );

        Undo.SetTransformParent(
            anchorObject.transform,
            portal.transform,
            "Parent Portal Label Anchor"
        );

        if (TryGetPortalBounds(portal, out Bounds bounds))
        {
            float padding = Mathf.Max(
                0.25f,
                bounds.size.y * 0.08f
            );

            anchorObject.transform.position = new Vector3(
                bounds.center.x,
                bounds.max.y + padding,
                bounds.center.z
            );
        }
        else
        {
            anchorObject.transform.localPosition =
                Vector3.up * 4f;
        }

        return anchorObject.transform;
    }

    private static void DisableOldWorldLabel(
        Transform anchor
    )
    {
        TextMeshPro oldText =
            anchor.GetComponent<TextMeshPro>();

        if (oldText != null)
        {
            Undo.RecordObject(
                oldText,
                "Disable Old Portal Text"
            );

            oldText.enabled = false;
        }

        PortalFloatingLabel oldFloatingLabel =
            anchor.GetComponent<PortalFloatingLabel>();

        if (oldFloatingLabel != null)
        {
            Undo.RecordObject(
                oldFloatingLabel,
                "Disable Old Floating Label"
            );

            oldFloatingLabel.enabled = false;
        }
    }

    private static void ConfigureNewLabel(
        RectTransform labelRect,
        TextMeshProUGUI labelText
    )
    {
        labelRect.anchorMin =
            new Vector2(0.5f, 0.5f);

        labelRect.anchorMax =
            new Vector2(0.5f, 0.5f);

        labelRect.pivot =
            new Vector2(0.5f, 0.5f);

        labelRect.anchoredPosition =
            Vector2.zero;

        labelRect.sizeDelta =
            new Vector2(600f, 80f);

        labelRect.localRotation =
            Quaternion.identity;

        labelRect.localScale =
            Vector3.one;

        labelText.alignment =
            TextAlignmentOptions.Center;

        labelText.fontStyle =
            FontStyles.Bold;

        labelText.fontSize = 32f;
        labelText.enableAutoSizing = false;

        labelText.color =
            new Color32(220, 248, 255, 255);

        labelText.outlineColor =
            new Color32(5, 25, 40, 255);

        labelText.outlineWidth = 0.2f;
        labelText.raycastTarget = false;
    }

    private static bool TryGetPortalBounds(
        HomeHubPortal portal,
        out Bounds combinedBounds
    )
    {
        Renderer[] renderers =
            portal.GetComponentsInChildren<Renderer>(true);

        combinedBounds = default;
        bool foundRenderer = false;

        foreach (Renderer portalRenderer in renderers)
        {
            if (portalRenderer.GetComponent<TextMeshPro>() != null)
                continue;

            if (portalRenderer is ParticleSystemRenderer)
                continue;

            if (!foundRenderer)
            {
                combinedBounds = portalRenderer.bounds;
                foundRenderer = true;
            }
            else
            {
                combinedBounds.Encapsulate(
                    portalRenderer.bounds
                );
            }
        }

        return foundRenderer;
    }
}

#endif