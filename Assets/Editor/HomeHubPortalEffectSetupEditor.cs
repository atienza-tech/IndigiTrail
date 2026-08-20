#if UNITY_EDITOR

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class HomeHubPortalEffectSetupEditor
{
    private const string ShaderName =
        "IndigiTrail/Portal Energy URP";

    private const string MaterialName =
        "M_PortalEnergy";

    private const string EffectRootName =
        "PortalEnergyEffect";

    private const string SurfaceName =
        "PortalEnergySurface";

    [MenuItem(
        "Tools/IndigiTrail/Setup Portal Energy Effects"
    )]
    public static void SetupPortalEffects()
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

        Material portalMaterial =
            FindOrCreatePortalMaterial();

        if (portalMaterial == null)
            return;

        int configuredCount = 0;

        foreach (HomeHubPortal portal in portals)
        {
            SetupPortalEffect(
                portal,
                portalMaterial
            );

            configuredCount++;
        }

        EditorSceneManager.MarkSceneDirty(
            portals[0].gameObject.scene
        );

        AssetDatabase.SaveAssets();

        Debug.Log(
            $"[IndigiTrail] Configured portal effects for " +
            $"{configuredCount} portals."
        );
    }

    private static Material FindOrCreatePortalMaterial()
    {
        string[] materialGuids =
            AssetDatabase.FindAssets(
                $"{MaterialName} t:Material"
            );

        foreach (string guid in materialGuids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            Material existingMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(
                    path
                );

            if (existingMaterial != null &&
                existingMaterial.shader != null &&
                existingMaterial.shader.name == ShaderName)
            {
                return existingMaterial;
            }
        }

        Shader portalShader = Shader.Find(ShaderName);

        if (portalShader == null)
        {
            Debug.LogError(
                $"[IndigiTrail] Shader '{ShaderName}' " +
                "could not be found."
            );

            return null;
        }

        EnsureFolderExists("Assets/Materials");

        string materialPath =
            $"Assets/Materials/{MaterialName}.mat";

        Material portalMaterial =
            new Material(portalShader);

        portalMaterial.name = MaterialName;

        AssetDatabase.CreateAsset(
            portalMaterial,
            materialPath
        );

        return portalMaterial;
    }

    private static void SetupPortalEffect(
        HomeHubPortal portal,
        Material portalMaterial
    )
    {
        Transform effectRoot =
            portal.transform.Find(EffectRootName);

        if (effectRoot == null)
        {
            GameObject effectObject =
                new GameObject(EffectRootName);

            Undo.RegisterCreatedObjectUndo(
                effectObject,
                "Create Portal Energy Effect"
            );

            Undo.SetTransformParent(
                effectObject.transform,
                portal.transform,
                "Parent Portal Energy Effect"
            );

            effectRoot = effectObject.transform;
        }

        ResetLocalTransform(effectRoot);

        Transform surface =
            effectRoot.Find(SurfaceName);

        if (surface == null)
        {
            GameObject surfaceObject =
                GameObject.CreatePrimitive(
                    PrimitiveType.Quad
                );

            surfaceObject.name = SurfaceName;

            Undo.RegisterCreatedObjectUndo(
                surfaceObject,
                "Create Portal Energy Surface"
            );

            Undo.SetTransformParent(
                surfaceObject.transform,
                effectRoot,
                "Parent Portal Energy Surface"
            );

            Collider surfaceCollider =
                surfaceObject.GetComponent<Collider>();

            if (surfaceCollider != null)
            {
                Undo.DestroyObjectImmediate(
                    surfaceCollider
                );
            }

            surface = surfaceObject.transform;
        }

        MeshRenderer surfaceRenderer =
            surface.GetComponent<MeshRenderer>();

        Undo.RecordObject(
            surfaceRenderer,
            "Configure Portal Energy Renderer"
        );

        surfaceRenderer.sharedMaterial =
            portalMaterial;

        surfaceRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        surfaceRenderer.receiveShadows = false;
        surfaceRenderer.lightProbeUsage =
            LightProbeUsage.Off;

        surfaceRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;

        if (TryGetPortalLocalBounds(
                portal,
                effectRoot,
                out Bounds portalBounds))
        {
            PositionSurface(
                surface,
                portalBounds
            );
        }
        else
        {
            surface.localPosition =
                new Vector3(0f, 2.5f, 0f);

            surface.localRotation =
                Quaternion.identity;

            surface.localScale =
                new Vector3(2f, 3f, 1f);
        }

        SerializedObject portalSerialized =
            new SerializedObject(portal);

        portalSerialized
            .FindProperty("unlockedEffectRoot")
            .objectReferenceValue =
                effectRoot.gameObject;

        portalSerialized.ApplyModifiedProperties();

        effectRoot.gameObject.SetActive(true);

        EditorUtility.SetDirty(portal);
        EditorUtility.SetDirty(effectRoot.gameObject);
        EditorUtility.SetDirty(surface.gameObject);
    }

    private static void PositionSurface(
        Transform surface,
        Bounds portalBounds
    )
    {
        float openingWidth =
            portalBounds.size.x * 0.36f;

        float openingHeight =
            portalBounds.size.y * 0.44f;

        float openingCenterY =
            portalBounds.min.y +
            portalBounds.size.y * 0.48f;

        surface.localPosition = new Vector3(
            portalBounds.center.x,
            openingCenterY,
            portalBounds.center.z
        );

        surface.localRotation =
            Quaternion.identity;

        surface.localScale = new Vector3(
            openingWidth,
            openingHeight,
            1f
        );
    }

    private static bool TryGetPortalLocalBounds(
        HomeHubPortal portal,
        Transform effectRoot,
        out Bounds combinedBounds
    )
    {
        Renderer[] renderers =
            portal.GetComponentsInChildren<Renderer>(
                true
            );

        combinedBounds = default;
        bool foundRenderer = false;

        foreach (Renderer portalRenderer in renderers)
        {
            if (portalRenderer.transform.IsChildOf(
                    effectRoot))
            {
                continue;
            }

            if (portalRenderer.GetComponent<TMP_Text>() != null)
                continue;

            if (portalRenderer is ParticleSystemRenderer)
                continue;

            Bounds rendererBounds =
                GetRendererBoundsInPortalSpace(
                    portalRenderer,
                    portal.transform
                );

            if (!foundRenderer)
            {
                combinedBounds = rendererBounds;
                foundRenderer = true;
            }
            else
            {
                combinedBounds.Encapsulate(
                    rendererBounds
                );
            }
        }

        return foundRenderer;
    }

    private static Bounds GetRendererBoundsInPortalSpace(
        Renderer targetRenderer,
        Transform portalTransform
    )
    {
        Bounds localBounds =
            targetRenderer.localBounds;

        Matrix4x4 rendererToPortal =
            portalTransform.worldToLocalMatrix *
            targetRenderer.transform.localToWorldMatrix;

        Vector3 center = localBounds.center;
        Vector3 extents = localBounds.extents;

        Bounds convertedBounds = default;
        bool initialized = false;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner =
                        center +
                        Vector3.Scale(
                            extents,
                            new Vector3(x, y, z)
                        );

                    Vector3 convertedCorner =
                        rendererToPortal.MultiplyPoint3x4(
                            corner
                        );

                    if (!initialized)
                    {
                        convertedBounds =
                            new Bounds(
                                convertedCorner,
                                Vector3.zero
                            );

                        initialized = true;
                    }
                    else
                    {
                        convertedBounds.Encapsulate(
                            convertedCorner
                        );
                    }
                }
            }
        }

        return convertedBounds;
    }

    private static void ResetLocalTransform(
        Transform target
    )
    {
        target.localPosition = Vector3.zero;
        target.localRotation = Quaternion.identity;
        target.localScale = Vector3.one;
    }

    private static void EnsureFolderExists(
        string folderPath
    )
    {
        if (AssetDatabase.IsValidFolder(folderPath))
            return;

        AssetDatabase.CreateFolder(
            "Assets",
            "Materials"
        );
    }
}

#endif