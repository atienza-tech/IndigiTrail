#if UNITY_EDITOR

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HomeHubPortalLabelSetupEditor
{
    private const string LabelObjectName = "FloatingName";

    [MenuItem("Tools/IndigiTrail/Setup Portal Floating Labels")]
    public static void SetupPortalLabels()
    {
        HomeHubPortal[] portals = Object.FindObjectsByType<HomeHubPortal>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        if (portals.Length == 0)
        {
            Debug.LogWarning(
                "[IndigiTrail] No HomeHubPortal components were found."
            );
            return;
        }

        int configuredCount = 0;

        foreach (HomeHubPortal portal in portals)
        {
            SetupLabel(portal);
            configuredCount++;
        }

        Debug.Log(
            $"[IndigiTrail] Created/configured {configuredCount} portal labels."
        );
    }

    private static void SetupLabel(HomeHubPortal portal)
    {
        SerializedObject portalSerialized = new SerializedObject(portal);

        string displayName = portalSerialized
            .FindProperty("displayName")
            .stringValue;

        Transform existingLabel = portal.transform.Find(LabelObjectName);

        GameObject labelObject;
        TextMeshPro labelText;

        if (existingLabel == null)
        {
            labelObject = new GameObject(
                LabelObjectName,
                typeof(RectTransform),
                typeof(TextMeshPro)
            );

            Undo.RegisterCreatedObjectUndo(
                labelObject,
                "Create Portal Floating Label"
            );

            Undo.SetTransformParent(
                labelObject.transform,
                portal.transform,
                "Parent Portal Floating Label"
            );

            labelText = labelObject.GetComponent<TextMeshPro>();
        }
        else
        {
            labelObject = existingLabel.gameObject;
            labelText = labelObject.GetComponent<TextMeshPro>();

            if (labelText == null)
            {
                labelText = Undo.AddComponent<TextMeshPro>(labelObject);
            }
        }

        ConfigureText(labelText, displayName);
        PositionLabel(portal, labelObject.transform);

        PortalFloatingLabel floatingLabel =
            labelObject.GetComponent<PortalFloatingLabel>();

        if (floatingLabel == null)
        {
            Undo.AddComponent<PortalFloatingLabel>(labelObject);
        }

        // Automatically assign the TMP component to HomeHubPortal.
        SerializedProperty floatingNameProperty =
            portalSerialized.FindProperty("floatingNameText");

        floatingNameProperty.objectReferenceValue = labelText;

        portalSerialized.ApplyModifiedProperties();

        EditorUtility.SetDirty(portal);
        EditorUtility.SetDirty(labelObject);

        EditorSceneManager.MarkSceneDirty(portal.gameObject.scene);
    }

    private static void ConfigureText(
     TextMeshPro text,
     string displayName
 )
    {
        Undo.RecordObject(text, "Configure Portal Label");

        text.text = displayName;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(220, 248, 255, 255);
        text.outlineColor = new Color32(5, 25, 40, 255);
        text.outlineWidth = 0.25f;
    }

    private static void PositionLabel(
        HomeHubPortal portal,
        Transform labelTransform
    )
    {
        if (!TryGetPortalBounds(portal, out Bounds portalBounds))
        {
            labelTransform.localPosition = Vector3.up * 4f;
            labelTransform.localRotation = Quaternion.identity;
            labelTransform.localScale = Vector3.one * 0.1f;
            return;
        }

        float verticalPadding = Mathf.Max(
            0.25f,
            portalBounds.size.y * 0.08f
        );

        // Position the label automatically above the complete portal model.
        labelTransform.position = new Vector3(
            portalBounds.center.x,
            portalBounds.max.y + verticalPadding,
            portalBounds.center.z
        );

        labelTransform.rotation = portal.transform.rotation;

        // Keep the label width proportional to the portal.
        float desiredWorldScale =
            Mathf.Max(0.01f, portalBounds.size.x * 0.075f);

        Vector3 parentScale = portal.transform.lossyScale;

        float averageParentScale = Mathf.Max(
            0.0001f,
            (Mathf.Abs(parentScale.x) + Mathf.Abs(parentScale.y)) * 0.5f
        );

        float localScale = desiredWorldScale / averageParentScale;
        labelTransform.localScale = Vector3.one * localScale;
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
            // Do not include labels or particle effects in portal dimensions.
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
                combinedBounds.Encapsulate(portalRenderer.bounds);
            }
        }

        return foundRenderer;
    }
}

#endif