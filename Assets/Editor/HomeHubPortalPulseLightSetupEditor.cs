#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HomeHubPortalPulseLightSetupEditor
{
    private const string EffectRootName =
        "PortalEnergyEffect";

    private const string SurfaceName =
        "PortalEnergySurface";

    private const string LightObjectName =
        "PortalPulseLight";

    [MenuItem(
        "Tools/IndigiTrail/Setup Portal Pulse Lights"
    )]
    public static void SetupPulseLights()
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

        int configuredCount = 0;

        for (int index = 0;
             index < portals.Length;
             index++)
        {
            if (SetupPortalLight(
                    portals[index],
                    index))
            {
                configuredCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(
            portals[0].gameObject.scene
        );

        Debug.Log(
            $"[IndigiTrail] Added pulsing lights to " +
            $"{configuredCount} portals."
        );
    }

    private static bool SetupPortalLight(
        HomeHubPortal portal,
        int portalIndex
    )
    {
        Transform effectRoot =
            portal.transform.Find(EffectRootName);

        if (effectRoot == null)
        {
            Debug.LogWarning(
                $"[IndigiTrail] {portal.name} does not have " +
                $"{EffectRootName}. Run the portal effect " +
                "setup first.",
                portal
            );

            return false;
        }

        Transform surface =
            effectRoot.Find(SurfaceName);

        Transform lightTransform =
            effectRoot.Find(LightObjectName);

        GameObject lightObject;

        if (lightTransform == null)
        {
            lightObject =
                new GameObject(LightObjectName);

            Undo.RegisterCreatedObjectUndo(
                lightObject,
                "Create Portal Pulse Light"
            );

            Undo.SetTransformParent(
                lightObject.transform,
                effectRoot,
                "Parent Portal Pulse Light"
            );

            lightTransform =
                lightObject.transform;
        }
        else
        {
            lightObject =
                lightTransform.gameObject;
        }

        Light portalLight =
            lightObject.GetComponent<Light>();

        if (portalLight == null)
        {
            portalLight =
                Undo.AddComponent<Light>(
                    lightObject
                );
        }

        PortalPulseLight pulseController =
            lightObject.GetComponent<PortalPulseLight>();

        if (pulseController == null)
        {
            pulseController =
                Undo.AddComponent<PortalPulseLight>(
                    lightObject
                );
        }

        lightTransform.localRotation =
            Quaternion.identity;

        lightTransform.localScale =
            Vector3.one;

        if (surface != null)
        {
            lightTransform.localPosition =
                surface.localPosition;
        }
        else
        {
            lightTransform.localPosition =
                new Vector3(0f, 2.5f, 0f);
        }

        float recommendedRange = 5f;

        if (surface != null)
        {
            float largestOpeningDimension =
                Mathf.Max(
                    Mathf.Abs(surface.localScale.x),
                    Mathf.Abs(surface.localScale.y)
                );

            recommendedRange = Mathf.Clamp(
                largestOpeningDimension * 1.25f,
                3f,
                8f
            );
        }

        SerializedObject pulseSerialized =
            new SerializedObject(pulseController);

        pulseSerialized
            .FindProperty("lightRange")
            .floatValue = recommendedRange;

        pulseSerialized
            .FindProperty("phaseOffset")
            .floatValue = portalIndex * 0.65f;

        pulseSerialized.ApplyModifiedProperties();

        Undo.RecordObject(
            portalLight,
            "Configure Portal Light"
        );

        portalLight.type = LightType.Point;
        portalLight.color =
            new Color(0.1f, 0.75f, 1f, 1f);

        portalLight.range = recommendedRange;
        portalLight.intensity = 1.2f;
        portalLight.shadows = LightShadows.None;
        portalLight.lightmapBakeType =
            LightmapBakeType.Realtime;

        EditorUtility.SetDirty(lightObject);
        EditorUtility.SetDirty(portalLight);
        EditorUtility.SetDirty(pulseController);

        return true;
    }
}

#endif