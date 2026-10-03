using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles both close-range interaction prompts and long-range discovery guidance.
///
/// Discovery behavior:
/// - A tiny white ring marks ONE current interactable from a distance.
/// - The marker is only shown when there is clear line-of-sight to the interactable.
/// - Once the player enters interactionRadius, the hollow ring becomes a filled white
///   circle while the normal "Press E" prompt appears.
/// - Quest-locked/completed interactables are ignored because GetInteractionText()
///   returns an empty string for them.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField, Min(0.25f)] private float interactionRadius = 1.2f;
    [SerializeField] private InteractionPromptUI promptUI;

    [Header("Conversation Facing")]
    [Tooltip("When enabled, pressing E on a character/NPC automatically makes the player face that character before interaction begins.")]
    [SerializeField] private bool autoFaceCharacterInteractables = true;

    [Header("Discovery Marker")]
    [Tooltip("Maximum distance at which an available interactable can show the small discovery circle.")]
    [SerializeField, Min(1f)] private float discoveryRadius = 18f;

    // Marker presentation is intentionally runtime-owned.
    // Do not serialize these values: existing scene/prefab instances can retain old
    // serialized values even after changing script defaults.
    [Header("Marker Tuning")]
    [Tooltip("Marker size in screen pixels. This stays editable in the Inspector.")]
    [SerializeField, Range(2f, 40f)] private float markerSizePixelsEditable = 8f;

    [Tooltip("Vertical world-space offset above the visible model.")]
    [SerializeField, Range(-0.25f, 2f)] private float markerHeightOffsetEditable = 0.08f;

    [Tooltip("Animation speed multiplier. Lower = slower, higher = faster.")]
    [SerializeField, Range(0.05f, 3f)] private float markerAnimationSpeedEditable = 0.45f;

    [Tooltip("How much the marker expands/contracts while pulsing. 0.18 = clearly visible but still subtle.")]
    [SerializeField, Range(0f, 0.40f)] private float markerPulseAmountEditable = 0.18f;

    [Header("Marker Transitions")]
    [Tooltip("How quickly the marker grows/fades in when it appears.")]
    [SerializeField, Range(0.05f, 1f)] private float markerShowDurationEditable = 0.18f;

    [Tooltip("How quickly the hollow ring morph transition plays when entering/leaving interaction range.")]
    [SerializeField, Range(0.05f, 1f)] private float markerFillTransitionDurationEditable = 0.14f;

    private const float RuntimeMarkerFarScale = 0.25f;

    [Tooltip("How often nearby interactables are rescanned. Lower = more responsive, higher = cheaper.")]
    [SerializeField, Range(0.03f, 0.5f)] private float discoveryScanInterval = 0.08f;

    [Tooltip("Layers containing interactable colliders.")]
    [SerializeField] private LayerMask interactableLayers = ~0;

    [Tooltip("Solid layers that can block line-of-sight to an interactable.")]
    [SerializeField] private LayerMask lineOfSightLayers = ~0;

    [Tooltip("Optional camera override. If empty, Camera.main is used.")]
    [SerializeField] private Camera interactionCamera;

    [Header("Marker Appearance")]
    [Tooltip("Marker color remains pure white. Size, height, and pulse are editable under Marker Tuning.")]
    [SerializeField, HideInInspector] private bool runtimeMarkerStyle = true;

    [Header("State")]
    public bool InteractionEnabled = true;

    private IInteractable nearestInteractable;
    private Collider nearestInteractableCollider;
    private string nearestInteractionText;

    // Hold-to-collect state. Only interactables implementing IHoldInteractable
    // opt into this behavior; NPCs, observations, exits, etc. still use normal Press E.
    private IInteractable holdInteractionTarget;
    private float holdInteractionElapsed;
    private bool waitForHoldRelease;

    private IInteractable discoveryInteractable;
    private Collider discoveryCollider;

    // Visual target is intentionally separate from the logical discovery target.
    // When the marker starts hiding, this reference is retained until the shrink/fade
    // transition finishes so the marker keeps following the object perfectly.
    private IInteractable markerTrackingInteractable;
    private Collider markerTrackingCollider;

    private float nextDiscoveryScanTime;

    // Smooth visual transition state. Tracking itself remains immediate; show/fill
    // presentation is animated, while hiding is immediate.
    private float markerVisibility01;
    private float markerVisibilityVelocity;
    private float markerFill01;
    private float markerFillVelocity;
    private bool markerWantsVisible;
    private bool markerWantsFilled;

    // Reused physics buffers: no per-frame OverlapSphere/Raycast allocations.
    private readonly Collider[] overlapBuffer = new Collider[128];
    private readonly RaycastHit[] visibilityHitBuffer = new RaycastHit[32];

    // Runtime marker UI.
    private GameObject markerCanvasObject;
    private RectTransform markerRect;
    private Image markerImage;
    private Image markerFilledImage;
    private CanvasGroup markerCanvasGroup;
    private Texture2D markerTexture;
    private Sprite markerSprite;
    private Texture2D markerFilledTexture;
    private Sprite markerFilledSprite;

    private void Awake()
    {
        // The Player prefab can be shared across scenes, so its Prompt UI reference
        // may intentionally be left unassigned. Resolve the scene's InteractionPromptUI
        // automatically so Hold-E progress feedback works in every week/scene.
        if (promptUI == null)
            promptUI = FindFirstObjectByType<InteractionPromptUI>();

        ResolveCamera();
        EnsureMarkerUI();
        HideDiscoveryMarkerImmediate();
    }

    private void Update()
    {
        if (!CentralSaveSystem.IsCurrentSceneReady || !InteractionEnabled)
        {
            ClearTargetsAndUI();
            return;
        }

        if (Time.unscaledTime >= nextDiscoveryScanTime)
        {
            nextDiscoveryScanTime =
                Time.unscaledTime + Mathf.Max(0.03f, discoveryScanInterval);

            ScanInteractables();
        }

        ProcessInteractionInput();
    }

    private void OnEnable()
    {
        Canvas.willRenderCanvases -= UpdateMarkerAtRenderTime;
        Canvas.willRenderCanvases += UpdateMarkerAtRenderTime;
    }

    /// <summary>
    /// Runs when Unity is about to render canvases. At this point the third-person /
    /// Cinemachine camera has already completed its frame movement, so the marker uses
    /// the FINAL camera position instead of trailing it by one frame.
    /// </summary>
    private void UpdateMarkerAtRenderTime()
    {
        if (!isActiveAndEnabled)
        {
            HideDiscoveryMarkerImmediate();
            return;
        }

        bool canShowMarker =
            CentralSaveSystem.IsCurrentSceneReady &&
            InteractionEnabled &&
            discoveryInteractable != null &&
            discoveryCollider != null;

        markerWantsVisible = canShowMarker;

        if (canShowMarker)
        {
            markerTrackingInteractable = discoveryInteractable;
            markerTrackingCollider = discoveryCollider;
            UpdateDiscoveryMarkerVisual();
        }
        else
        {
            // Continue following the LAST valid target until the hide transition ends.
            UpdateHidingMarkerTrackedVisual();
        }
    }

    /// <summary>
    /// One scan serves both systems:
    /// 1) nearest close-range interactable -> Press E prompt
    /// 2) nearest visible out-of-range interactable -> discovery circle
    /// </summary>
    private void ScanInteractables()
    {
        nearestInteractable = null;
        nearestInteractableCollider = null;
        nearestInteractionText = string.Empty;
        discoveryInteractable = null;
        discoveryCollider = null;

        float nearestInteractionDistance = Mathf.Infinity;
        float nearestDiscoveryDistance = Mathf.Infinity;

        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position,
            Mathf.Max(interactionRadius, discoveryRadius),
            overlapBuffer,
            interactableLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = overlapBuffer[i];
            if (hit == null)
                continue;

            IInteractable interactable = FindInteractable(hit);
            if (interactable == null)
                continue;

            string interactionText = interactable.GetInteractionText();

            // Quest-locked, completed, or otherwise unavailable interactables do not
            // advertise themselves and cannot steal the close-range prompt.
            if (string.IsNullOrWhiteSpace(interactionText))
                continue;

            Vector3 closestPoint = hit.ClosestPoint(transform.position);
            float distance = Vector3.Distance(transform.position, closestPoint);

            if (distance <= interactionRadius &&
                distance < nearestInteractionDistance)
            {
                nearestInteractionDistance = distance;
                nearestInteractable = interactable;
                nearestInteractableCollider = hit;
                nearestInteractionText = interactionText;
            }

            // Discovery is intentionally OUTSIDE the E-prompt range.
            if (distance <= interactionRadius ||
                distance > discoveryRadius ||
                distance >= nearestDiscoveryDistance)
            {
                continue;
            }

            if (!HasClearLineOfSight(interactable, hit))
                continue;

            nearestDiscoveryDistance = distance;
            discoveryInteractable = interactable;
            discoveryCollider = hit;
        }

        UpdatePrompt();

        // When close enough to interact, keep the marker on THIS target rather than
        // showing another discovery marker elsewhere. The visual switches from a hollow
        // ring to a filled circle while the normal Press E prompt remains visible.
        if (nearestInteractable != null && nearestInteractableCollider != null)
        {
            discoveryInteractable = nearestInteractable;
            discoveryCollider = nearestInteractableCollider;
        }
    }

    private void UpdatePrompt()
    {
        if (promptUI == null)
            return;

        if (nearestInteractable == null ||
            string.IsNullOrWhiteSpace(nearestInteractionText))
        {
            promptUI.HidePrompt();
            return;
        }

        IHoldInteractable holdInteractable =
            nearestInteractable as IHoldInteractable;

        if (holdInteractable != null &&
            holdInteractable.RequiresHoldInteraction)
        {
            float duration = Mathf.Max(0.05f, holdInteractable.HoldDuration);
            float progress = ReferenceEquals(holdInteractionTarget, nearestInteractable)
                ? Mathf.Clamp01(holdInteractionElapsed / duration)
                : 0f;

            promptUI.ShowHoldPrompt(nearestInteractionText, progress);
            return;
        }

        promptUI.ShowPrompt(nearestInteractionText);
    }

    /// <summary>
    /// Normal interactions still use a single E press. Quest pickup objects that
    /// implement IHoldInteractable require E to remain held for their configured
    /// duration. Releasing E early cancels and resets the collection progress.
    /// </summary>
    private void ProcessInteractionInput()
    {
        if (!Input.GetKey(KeyCode.E))
            waitForHoldRelease = false;

        if (nearestInteractable == null)
        {
            ResetHoldProgress();
            return;
        }

        IHoldInteractable holdInteractable =
            nearestInteractable as IHoldInteractable;

        bool requiresHold =
            holdInteractable != null &&
            holdInteractable.RequiresHoldInteraction;

        if (!requiresHold)
        {
            ResetHoldProgress();

            if (Input.GetKeyDown(KeyCode.E))
                ExecuteCurrentInteraction();

            return;
        }

        if (!ReferenceEquals(holdInteractionTarget, nearestInteractable))
        {
            holdInteractionTarget = nearestInteractable;
            holdInteractionElapsed = 0f;
        }

        // After one successful hold, require a real key release before another
        // collectible can start. This prevents chain-collecting by keeping E held.
        if (waitForHoldRelease)
        {
            UpdatePrompt();
            return;
        }

        if (!Input.GetKey(KeyCode.E))
        {
            if (holdInteractionElapsed > 0f)
                holdInteractionElapsed = 0f;

            UpdatePrompt();
            return;
        }

        float duration = Mathf.Max(0.05f, holdInteractable.HoldDuration);
        holdInteractionElapsed = Mathf.Min(
            duration,
            holdInteractionElapsed + Time.unscaledDeltaTime);

        UpdatePrompt();

        if (holdInteractionElapsed + 0.0001f < duration)
            return;

        waitForHoldRelease = true;
        ExecuteCurrentInteraction();
    }

    private void ExecuteCurrentInteraction()
    {
        if (nearestInteractable == null)
            return;

        // Character/NPC: face it first, then run the existing interaction.
        TryFaceCharacterBeforeInteraction(
            nearestInteractable,
            nearestInteractableCollider);

        nearestInteractable.Interact();
    }

    private void ResetHoldProgress()
    {
        holdInteractionTarget = null;
        holdInteractionElapsed = 0f;
    }

    private bool HasClearLineOfSight(IInteractable interactable, Collider targetCollider)
    {
        Camera cam = ResolveCamera();
        if (cam == null || targetCollider == null)
            return false;

        Component targetComponent = interactable as Component;
        if (targetComponent == null)
            return false;

        // Check the actual object body, not the floating marker. This prevents the circle
        // from appearing above a wall while the interactable itself is hidden behind it.
        Vector3 targetPoint = targetCollider.bounds.center;
        Vector3 origin = cam.transform.position;
        Vector3 direction = targetPoint - origin;
        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return true;

        direction /= distance;

        int count = Physics.RaycastNonAlloc(
            origin,
            direction,
            visibilityHitBuffer,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore);

        float closestBlockingDistance = Mathf.Infinity;
        bool targetWasHit = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit rayHit = visibilityHitBuffer[i];
            Collider hitCollider = rayHit.collider;

            if (hitCollider == null)
                continue;

            // Ignore the current player's body/colliders. Third-person cameras commonly
            // sit behind the character and otherwise raycast through the player first.
            if (hitCollider.transform.root == transform.root)
                continue;

            if (BelongsToInteractable(hitCollider.transform, targetComponent.transform))
            {
                targetWasHit = true;
                continue;
            }

            if (rayHit.distance < closestBlockingDistance)
                closestBlockingDistance = rayHit.distance;
        }

        // If the target collider is a trigger it may be ignored by the raycast. No solid
        // hit before targetPoint therefore still means clear line-of-sight.
        if (closestBlockingDistance == Mathf.Infinity)
            return true;

        // For a solid target collider, a blocker must be closer than the target.
        return targetWasHit && closestBlockingDistance >= distance - 0.08f;
    }

    private static bool BelongsToInteractable(Transform hit, Transform target)
    {
        if (hit == null || target == null)
            return false;

        return hit == target ||
               hit.IsChildOf(target) ||
               target.IsChildOf(hit);
    }

    private static IInteractable FindInteractable(Collider hit)
    {
        if (hit == null)
            return null;

        // Supports both colliders placed directly on the interactable and child colliders
        // used by NPC/model prefabs.
        IInteractable interactable = hit.GetComponent<IInteractable>();
        if (interactable != null)
            return interactable;

        return hit.GetComponentInParent<IInteractable>();
    }

    /// <summary>
    /// Makes the player face character-like interactables before their normal Interact()
    /// method runs. Static quest props are ignored.
    ///
    /// NPC detection uses SkinnedMeshRenderer rather than scene-specific tags or names,
    /// so existing humanoid NPCs can work across every week/scene without extra setup.
    /// </summary>
    private void TryFaceCharacterBeforeInteraction(
        IInteractable interactable,
        Collider interactionCollider)
    {
        if (!autoFaceCharacterInteractables || interactable == null)
            return;

        if (PlayerFaceConversationTarget.Instance == null)
            return;

        Component interactableComponent = interactable as Component;
        if (interactableComponent == null)
            return;

        Transform characterTarget = FindCharacterFacingTarget(
            interactableComponent,
            interactionCollider);

        if (characterTarget == null)
            return;

        PlayerFaceConversationTarget.Instance.FaceTarget(characterTarget);
    }

    /// <summary>
    /// Finds a transform that belongs to an animated/skinned character.
    /// This avoids turning the player toward normal static interactable objects.
    /// </summary>
    private static Transform FindCharacterFacingTarget(
        Component interactableComponent,
        Collider interactionCollider)
    {
        if (interactableComponent == null)
            return null;

        // Interaction component is somewhere inside the animated character.
        Animator parentAnimator = interactableComponent.GetComponentInParent<Animator>();
        if (parentAnimator != null &&
            parentAnimator.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
        {
            return parentAnimator.transform;
        }

        // Interaction component is on the NPC root and the animated model is below it.
        SkinnedMeshRenderer characterRenderer =
            interactableComponent.GetComponentInChildren<SkinnedMeshRenderer>(true);

        if (characterRenderer != null)
        {
            Animator characterAnimator =
                characterRenderer.GetComponentInParent<Animator>();

            return characterAnimator != null
                ? characterAnimator.transform
                : characterRenderer.transform;
        }

        // Interaction collider itself is inside the animated NPC hierarchy.
        if (interactionCollider != null)
        {
            Animator colliderAnimator =
                interactionCollider.GetComponentInParent<Animator>();

            if (colliderAnimator != null &&
                colliderAnimator.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                return colliderAnimator.transform;
            }
        }

        return null;
    }

    private void UpdateDiscoveryMarkerVisual()
    {
        IInteractable visualInteractable =
            markerTrackingInteractable != null
                ? markerTrackingInteractable
                : discoveryInteractable;

        Collider visualCollider =
            markerTrackingCollider != null
                ? markerTrackingCollider
                : discoveryCollider;

        if (visualInteractable == null ||
            visualCollider == null ||
            !InteractionEnabled)
        {
            markerWantsVisible = false;
            AnimateMarkerVisibilityOnly();
            return;
        }

        // Re-check visibility while the NPC/player/camera moves. The scan selects the
        // candidate; this prevents the marker lingering briefly after a wall occludes it.
        if (!HasClearLineOfSight(visualInteractable, visualCollider))
        {
            markerWantsVisible = false;
            AnimateMarkerVisibilityOnly();
            return;
        }

        Camera cam = ResolveCamera();
        if (cam == null)
        {
            markerWantsVisible = false;
            AnimateMarkerVisibilityOnly();
            return;
        }

        EnsureMarkerUI();

        bool isCloseInteractable =
            nearestInteractable != null &&
            nearestInteractableCollider != null &&
            ReferenceEquals(visualInteractable, nearestInteractable);

        markerWantsVisible = true;
        markerWantsFilled = isCloseInteractable;

        Vector3 worldMarkerPosition =
            GetMarkerWorldPosition(visualInteractable, visualCollider);

        Vector3 viewport = cam.WorldToViewportPoint(worldMarkerPosition);

        // Marker is only useful when it is actually on-screen and in front of the camera.
        if (viewport.z <= 0f ||
            viewport.x < 0f || viewport.x > 1f ||
            viewport.y < 0f || viewport.y > 1f)
        {
            markerWantsVisible = false;
            AnimateMarkerVisibilityOnly();
            return;
        }

        Vector3 screenPoint = cam.WorldToScreenPoint(worldMarkerPosition);

        // Track the target directly with no interpolation/delay.
        Vector2 targetScreenPosition =
            new Vector2(screenPoint.x, screenPoint.y);

        // Slow centered pulse. There is intentionally NO positional bob here:
        // the RectTransform stays fixed on its exact center pivot.
        float animationSpeed =
            Mathf.Max(0.01f, markerAnimationSpeedEditable);

        // Speed is a direct multiplier now:
        // 0.25 = very slow, 0.45 = slow/default, 1.0 = normal, 2.0 = fast.
        float animationPhase =
            Time.unscaledTime * animationSpeed * Mathf.PI * 2f;

        float pulseSin = Mathf.Sin(animationPhase);
        float pulse =
            1f + pulseSin * markerPulseAmountEditable;

        // Screen-space UI normally stays the same pixel size at every distance.
        // Add an explicit distance scale so the marker becomes progressively smaller
        // as the player moves away, then disappears at discoveryRadius.
        Vector3 closestPoint =
            visualCollider.ClosestPoint(transform.position);

        float playerDistance =
            Vector3.Distance(transform.position, closestPoint);

        float distance01 =
            Mathf.InverseLerp(interactionRadius, discoveryRadius, playerDistance);

        // Close-range filled marker stays at base size. Once outside interaction range,
        // the hollow discovery ring progressively shrinks toward the discovery limit.
        float distanceScale =
            isCloseInteractable
                ? 1f
                : Mathf.Lerp(
                    1f,
                    RuntimeMarkerFarScale,
                    Mathf.SmoothStep(0f, 1f, distance01));

        markerRect.anchoredPosition = targetScreenPosition;

        UpdateMarkerTransitionState();

        // Grow in / shrink out while keeping the normal distance scaling and pulse.
        float transitionScale =
            Mathf.SmoothStep(0f, 1f, markerVisibility01);

        markerRect.localScale =
            Vector3.one * distanceScale * pulse * transitionScale;

        if (!markerCanvasObject.activeSelf && markerVisibility01 > 0.001f)
            markerCanvasObject.SetActive(true);

        // Crossfade hollow -> filled instead of snapping instantly.
        if (markerImage != null)
            markerImage.color = new Color(1f, 1f, 1f, 1f - markerFill01);

        if (markerFilledImage != null)
            markerFilledImage.color = new Color(1f, 1f, 1f, markerFill01);

        // Pulse opacity remains visible, multiplied by show/hide transition.
        float pulse01 = (pulseSin + 1f) * 0.5f;
        markerCanvasGroup.alpha =
            Mathf.Lerp(0.68f, 1f, pulse01) * markerVisibility01;

        if (!markerWantsVisible && markerVisibility01 <= 0.001f)
            markerCanvasObject.SetActive(false);
    }

    /// <summary>
    /// Positions the marker just above the VISIBLE model rather than above an oversized
    /// interaction trigger. This keeps NPC/object markers visually attached to the mesh.
    /// </summary>
    private Vector3 GetMarkerWorldPosition(
        IInteractable interactable,
        Collider fallbackCollider)
    {
        Component interactableComponent = interactable as Component;

        if (interactableComponent != null)
        {
            Renderer[] renderers =
                interactableComponent.GetComponentsInChildren<Renderer>(true);

            Bounds combinedCharacterBounds = default;
            bool foundCharacterRenderer = false;

            // NPCs normally use SkinnedMeshRenderer. Prefer those exclusively so a
            // nearby stall, backdrop, sign, or prop under the same prefab/root cannot
            // move the marker above the wrong object.
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (!IsUsableMarkerRenderer(renderer) ||
                    !(renderer is SkinnedMeshRenderer))
                {
                    continue;
                }

                if (!foundCharacterRenderer)
                {
                    combinedCharacterBounds = renderer.bounds;
                    foundCharacterRenderer = true;
                }
                else
                {
                    combinedCharacterBounds.Encapsulate(renderer.bounds);
                }
            }

            if (foundCharacterRenderer)
            {
                return new Vector3(
                    combinedCharacterBounds.center.x,
                    combinedCharacterBounds.max.y + markerHeightOffsetEditable,
                    combinedCharacterBounds.center.z);
            }

            // Static interactable: select only the visual renderer nearest the actual
            // interaction collider instead of combining every renderer in the prefab.
            Renderer bestRenderer = null;
            float bestScore = Mathf.Infinity;
            Vector3 referencePoint =
                fallbackCollider != null
                    ? fallbackCollider.bounds.center
                    : interactableComponent.transform.position;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (!IsUsableMarkerRenderer(renderer))
                    continue;

                Bounds rendererBounds = renderer.bounds;

                // SqrDistance is zero when the reference point is inside the renderer.
                // Center distance breaks ties and favors the actual target model.
                float score =
                    rendererBounds.SqrDistance(referencePoint) * 10f +
                    (rendererBounds.center - referencePoint).sqrMagnitude;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestRenderer = renderer;
                }
            }

            if (bestRenderer != null)
            {
                Bounds visualBounds = bestRenderer.bounds;

                return new Vector3(
                    visualBounds.center.x,
                    visualBounds.max.y + markerHeightOffsetEditable,
                    visualBounds.center.z);
            }
        }

        if (fallbackCollider != null)
        {
            Bounds bounds = fallbackCollider.bounds;

            return new Vector3(
                bounds.center.x,
                bounds.max.y + markerHeightOffsetEditable,
                bounds.center.z);
        }

        return interactableComponent != null
            ? interactableComponent.transform.position +
              Vector3.up * markerHeightOffsetEditable
            : transform.position;
    }

    private static bool IsUsableMarkerRenderer(Renderer renderer)
    {
        return renderer != null &&
               renderer.enabled &&
               renderer.gameObject.activeInHierarchy &&
               !(renderer is ParticleSystemRenderer) &&
               !(renderer is TrailRenderer) &&
               !(renderer is LineRenderer);
    }

    private Camera ResolveCamera()
    {
        if (interactionCamera != null &&
            interactionCamera.isActiveAndEnabled)
        {
            return interactionCamera;
        }

        Camera main = Camera.main;
        if (main != null)
        {
            interactionCamera = main;
            return interactionCamera;
        }

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].isActiveAndEnabled)
            {
                interactionCamera = cameras[i];
                break;
            }
        }

        return interactionCamera;
    }

    private void EnsureMarkerUI()
    {
        if (markerCanvasObject != null)
            return;

        markerCanvasObject = new GameObject(
            "__IndigiTrailInteractableDiscoveryMarker",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasGroup));

        Canvas canvas = markerCanvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        markerCanvasGroup = markerCanvasObject.GetComponent<CanvasGroup>();
        markerCanvasGroup.interactable = false;
        markerCanvasGroup.blocksRaycasts = false;

        GameObject ringObject = new GameObject(
            "DiscoveryCircle",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        ringObject.transform.SetParent(markerCanvasObject.transform, false);

        markerRect = ringObject.GetComponent<RectTransform>();
        markerRect.anchorMin = Vector2.zero;
        markerRect.anchorMax = Vector2.zero;
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.localPosition = Vector3.zero;
        markerRect.localScale = Vector3.one;
        markerRect.sizeDelta = Vector2.one * markerSizePixelsEditable;

        markerImage = ringObject.GetComponent<Image>();
        markerImage.raycastTarget = false;
        markerImage.preserveAspect = true;
        markerImage.color = Color.white;

        GameObject filledObject = new GameObject(
            "DiscoveryCircleFilled",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        filledObject.transform.SetParent(markerRect, false);

        RectTransform filledRect = filledObject.GetComponent<RectTransform>();
        filledRect.anchorMin = Vector2.zero;
        filledRect.anchorMax = Vector2.one;
        filledRect.offsetMin = Vector2.zero;
        filledRect.offsetMax = Vector2.zero;
        filledRect.pivot = new Vector2(0.5f, 0.5f);

        markerFilledImage = filledObject.GetComponent<Image>();
        markerFilledImage.raycastTarget = false;
        markerFilledImage.preserveAspect = true;
        markerFilledImage.color = new Color(1f, 1f, 1f, 0f);

        markerTexture = BuildRingTexture(64, 12);
        markerTexture.name = "IndigiTrail_InteractableMarker_Runtime";

        markerSprite = Sprite.Create(
            markerTexture,
            new Rect(0f, 0f, markerTexture.width, markerTexture.height),
            new Vector2(0.5f, 0.5f),
            100f);

        markerFilledTexture = BuildFilledCircleTexture(64);
        markerFilledTexture.name = "IndigiTrail_InteractableMarkerFilled_Runtime";

        markerFilledSprite = Sprite.Create(
            markerFilledTexture,
            new Rect(0f, 0f, markerFilledTexture.width, markerFilledTexture.height),
            new Vector2(0.5f, 0.5f),
            100f);

        markerImage.sprite = markerSprite;
        markerFilledImage.sprite = markerFilledSprite;

        markerVisibility01 = 0f;
        markerFill01 = 0f;
        markerCanvasObject.SetActive(false);
    }

    private static Texture2D BuildRingTexture(int size, int thickness)
    {
        Texture2D texture =
            new Texture2D(size, size, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color solid = Color.white;

        float center = (size - 1) * 0.5f;
        float outerRadius = center - 1f;
        float innerRadius = outerRadius - thickness;

        float outerSq = outerRadius * outerRadius;
        float innerSq = innerRadius * innerRadius;

        for (int y = 0; y < size; y++)
        {
            float dy = y - center;

            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float distanceSq = dx * dx + dy * dy;

                texture.SetPixel(
                    x,
                    y,
                    distanceSq <= outerSq && distanceSq >= innerSq
                        ? solid
                        : clear);
            }
        }

        texture.Apply(false, false);
        return texture;
    }

    private static Texture2D BuildFilledCircleTexture(int size)
    {
        Texture2D texture =
            new Texture2D(size, size, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color solid = Color.white;

        float center = (size - 1) * 0.5f;
        float radius = center - 1f;
        float radiusSq = radius * radius;

        for (int y = 0; y < size; y++)
        {
            float dy = y - center;

            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float distanceSq = dx * dx + dy * dy;

                texture.SetPixel(
                    x,
                    y,
                    distanceSq <= radiusSq ? solid : clear);
            }
        }

        texture.Apply(false, false);
        return texture;
    }

    private void UpdateMarkerTransitionState()
    {
        float showDuration = Mathf.Max(0.01f, markerShowDurationEditable);
        float fillDuration = Mathf.Max(0.01f, markerFillTransitionDurationEditable);

        // SHOW stays smooth.
        if (markerWantsVisible)
        {
            markerVisibility01 = Mathf.SmoothDamp(
                markerVisibility01,
                1f,
                ref markerVisibilityVelocity,
                showDuration,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
        }
        else
        {
            // HIDE is intentionally immediate. No shrink/fade-out animation.
            markerVisibility01 = 0f;
            markerVisibilityVelocity = 0f;
        }

        float targetFill = markerWantsFilled ? 1f : 0f;

        markerFill01 = Mathf.SmoothDamp(
            markerFill01,
            targetFill,
            ref markerFillVelocity,
            fillDuration,
            Mathf.Infinity,
            Time.unscaledDeltaTime);
    }

    private void UpdateHidingMarkerTrackedVisual()
    {
        // User preference: hide immediately. No outgoing shrink/fade animation.
        HideDiscoveryMarkerImmediate();
    }

    private void AnimateMarkerVisibilityOnly()
    {
        if (markerCanvasObject == null)
            return;

        if (!markerWantsVisible)
        {
            HideDiscoveryMarkerImmediate();
            return;
        }

        markerWantsFilled = false;
        UpdateMarkerTransitionState();

        if (!markerCanvasObject.activeSelf && markerVisibility01 > 0.001f)
            markerCanvasObject.SetActive(true);

        float transitionScale =
            Mathf.SmoothStep(0f, 1f, markerVisibility01);

        markerRect.localScale = Vector3.one * transitionScale;
        markerCanvasGroup.alpha = markerVisibility01;

        if (markerImage != null)
            markerImage.color = new Color(1f, 1f, 1f, 1f - markerFill01);

        if (markerFilledImage != null)
            markerFilledImage.color = new Color(1f, 1f, 1f, markerFill01);
    }

    private void HideDiscoveryMarkerImmediate()
    {
        markerWantsVisible = false;
        markerWantsFilled = false;
        markerVisibility01 = 0f;
        markerVisibilityVelocity = 0f;
        markerFill01 = 0f;
        markerFillVelocity = 0f;
        markerTrackingInteractable = null;
        markerTrackingCollider = null;

        if (markerCanvasObject != null)
            markerCanvasObject.SetActive(false);
    }

    private void ClearTargetsAndUI()
    {
        // Preserve the current marker target for the outgoing hide animation.
        if (markerTrackingInteractable == null && discoveryInteractable != null)
            markerTrackingInteractable = discoveryInteractable;

        if (markerTrackingCollider == null && discoveryCollider != null)
            markerTrackingCollider = discoveryCollider;

        nearestInteractable = null;
        nearestInteractableCollider = null;
        nearestInteractionText = string.Empty;
        discoveryInteractable = null;
        discoveryCollider = null;
        ResetHoldProgress();

        if (promptUI != null)
            promptUI.HidePrompt();

        markerWantsVisible = false;
        markerWantsFilled = false;

        if (isActiveAndEnabled)
            UpdateHidingMarkerTrackedVisual();
        else
            HideDiscoveryMarkerImmediate();
    }

    public void EnableInteraction()
    {
        // Week managers normally re-enable interaction after a conversation ends.
        // Release the forced facing state at the same time.
        if (PlayerFaceConversationTarget.Instance != null)
            PlayerFaceConversationTarget.Instance.StopFacingTarget();

        InteractionEnabled = true;
        nextDiscoveryScanTime = 0f;
        ScanInteractables();
    }

    public void DisableInteraction()
    {
        InteractionEnabled = false;
        ClearTargetsAndUI();
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= UpdateMarkerAtRenderTime;
        ClearTargetsAndUI();
    }

    private void OnDestroy()
    {
        Canvas.willRenderCanvases -= UpdateMarkerAtRenderTime;
        if (markerSprite != null)
            Destroy(markerSprite);

        if (markerTexture != null)
            Destroy(markerTexture);

        if (markerFilledSprite != null)
            Destroy(markerFilledSprite);

        if (markerFilledTexture != null)
            Destroy(markerFilledTexture);

        if (markerCanvasObject != null)
            Destroy(markerCanvasObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRadius);

        Gizmos.color = new Color(IndigiTrailUITheme.Gold.r,
            IndigiTrailUITheme.Gold.g,
            IndigiTrailUITheme.Gold.b,
            0.55f);
        Gizmos.DrawWireSphere(transform.position, discoveryRadius);
    }
}
