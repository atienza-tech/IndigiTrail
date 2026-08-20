using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class HomeHubPortal : MonoBehaviour
{
    [Header("Portal Identity")]
    [Tooltip("Must exactly match the moduleKey stored in Firestore.")]
    [SerializeField] private string moduleKey;

    [SerializeField] private string displayName = "Portal";

    [Header("Portal Interaction")]
    [SerializeField] private PortalLoader portalLoader;
    [SerializeField] private Collider interactionTrigger;

    [Header("Optional Visuals")]
    [Tooltip("The animated portal effect shown when this portal is unlocked.")]
    [SerializeField] private GameObject unlockedEffectRoot;

    [Tooltip("Optional visual displayed while the portal is locked.")]
    [SerializeField] private GameObject lockedVisualRoot;

    [Tooltip("Optional world-space TextMeshPro name above the portal.")]
    [SerializeField] private TMP_Text floatingNameText;

    [SerializeField] private Color unlockedNameColor = Color.white;
    [SerializeField] private Color lockedNameColor = Color.gray;

    public string ModuleKey => moduleKey;
    public bool IsUnlocked { get; private set; }

    /// <summary>
    /// Called by HomeHubPortalManager whenever Firestore access changes.
    /// </summary>
    public void SetUnlocked(bool unlocked)
    {
        IsUnlocked = unlocked;

        // Prevent locked portals from loading their assigned scene.
        if (interactionTrigger != null)
        {
            interactionTrigger.enabled = unlocked;
        }

        if (portalLoader != null)
        {
            portalLoader.enabled = unlocked;
        }

        if (unlockedEffectRoot != null)
        {
            unlockedEffectRoot.SetActive(unlocked);
        }

        if (lockedVisualRoot != null)
        {
            lockedVisualRoot.SetActive(!unlocked);
        }

        UpdateFloatingName();
    }

    private void UpdateFloatingName()
    {
        if (floatingNameText == null)
            return;

        if (IsUnlocked)
        {
            floatingNameText.text =
                $"{displayName}\n" +
                "<color=#FF00D0>OPEN</color>";

            floatingNameText.color =
                unlockedNameColor;
        }
        else
        {
            floatingNameText.text =
                $"{displayName}\n" +
                "<color=#A0A0A0>LOCKED</color>";

            floatingNameText.color =
                lockedNameColor;
        }
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = gameObject.name;
        }
    }
}