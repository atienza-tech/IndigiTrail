using DialogueEditor;
using StarterAssets;
using UnityEngine;

/// <summary>
/// Keeps the player stationary during NPC dialogue while allowing the Animator to keep
/// running normally in an idle loop. Movement/controller simulation is paused, but the
/// animation is never frozen with Animator.speed = 0.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(30000)]
public sealed class IndigiTrailPlayerModalGuard : MonoBehaviour
{
    private ThirdPersonController thirdPersonController;
    private StarterAssetsInputs starterInputs;
    private Animator playerAnimator;

    private bool conversationHoldActive;
    private bool controllerDisabledByGuard;
    private bool animatorSpeedCaptured;
    private float animatorSpeedBeforeHold = 1f;

    public static void EnsureOnPlayers()
    {
        ThirdPersonController[] controllers = Resources.FindObjectsOfTypeAll<ThirdPersonController>();

        for (int i = 0; i < controllers.Length; i++)
        {
            ThirdPersonController controller = controllers[i];
            if (controller == null || !controller.gameObject.scene.IsValid() ||
                !controller.gameObject.activeInHierarchy)
                continue;

            if (controller.GetComponent<IndigiTrailPlayerModalGuard>() == null)
                controller.gameObject.AddComponent<IndigiTrailPlayerModalGuard>();
        }
    }

    public static void NotifyConversationStarted()
    {
        EnsureOnPlayers();

        IndigiTrailPlayerModalGuard[] guards =
            Resources.FindObjectsOfTypeAll<IndigiTrailPlayerModalGuard>();

        for (int i = 0; i < guards.Length; i++)
        {
            IndigiTrailPlayerModalGuard guard = guards[i];
            if (guard != null && guard.gameObject.scene.IsValid() && guard.gameObject.activeInHierarchy)
                guard.BeginConversationHold();
        }
    }

    public static void NotifyConversationClosed()
    {
        IndigiTrailPlayerModalGuard[] guards =
            Resources.FindObjectsOfTypeAll<IndigiTrailPlayerModalGuard>();

        for (int i = 0; i < guards.Length; i++)
        {
            IndigiTrailPlayerModalGuard guard = guards[i];
            if (guard != null && guard.gameObject.scene.IsValid())
                guard.EndConversationHold();
        }
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void Update()
    {
        ConversationManager conversation = ConversationManager.Instance;
        bool conversationActive = conversation != null && conversation.IsConversationActive;

        if (conversationActive)
        {
            if (!conversationHoldActive)
                BeginConversationHold();

            EnforceConversationHold();
        }
        else if (conversationHoldActive)
        {
            EndConversationHold();
        }
    }

    private void LateUpdate()
    {
        if (conversationHoldActive)
            EnforceConversationHold();
    }

    private void OnDisable()
    {
        if (conversationHoldActive)
            EndConversationHold();
    }

    private void BeginConversationHold()
    {
        ResolveReferences();

        if (conversationHoldActive)
            return;

        conversationHoldActive = true;

        CaptureAnimatorSpeed();
        ClearMovementInput();
        DisableControllerIfNeeded();
        EnterIdleAnimation();

    }

    private void EnforceConversationHold()
    {
        ResolveReferences();

        ClearMovementInput();
        DisableControllerIfNeeded();
        ResetLocomotionParameters();

        // Keep animation alive. If another script accidentally set speed to zero, recover
        // to the pre-dialogue speed (or 1 when that value was also zero).
        if (playerAnimator != null)
        {
            float liveSpeed = animatorSpeedCaptured && animatorSpeedBeforeHold > 0.001f
                ? animatorSpeedBeforeHold
                : 1f;
            playerAnimator.speed = liveSpeed;
        }

    }

    private void EndConversationHold()
    {
        if (!conversationHoldActive && !controllerDisabledByGuard && !animatorSpeedCaptured)
            return;

        conversationHoldActive = false;
        ClearMovementInput();

        if (playerAnimator != null)
        {
            ResetLocomotionParameters();
            if (animatorSpeedCaptured)
            {
                playerAnimator.speed = animatorSpeedBeforeHold > 0.001f
                    ? animatorSpeedBeforeHold
                    : 1f;
            }
        }

        animatorSpeedCaptured = false;

        if (controllerDisabledByGuard && thirdPersonController != null)
            thirdPersonController.enabled = true;

        controllerDisabledByGuard = false;

    }

    private void CaptureAnimatorSpeed()
    {
        if (playerAnimator == null || animatorSpeedCaptured)
            return;

        animatorSpeedBeforeHold = playerAnimator.speed;
        animatorSpeedCaptured = true;
    }

    private void DisableControllerIfNeeded()
    {
        if (thirdPersonController == null)
            return;

        if (thirdPersonController.enabled)
        {
            thirdPersonController.enabled = false;
            controllerDisabledByGuard = true;
        }
    }

    private void ClearMovementInput()
    {
        if (starterInputs == null)
            return;

        starterInputs.MoveInput(Vector2.zero);
        starterInputs.LookInput(Vector2.zero);
        starterInputs.JumpInput(false);
        starterInputs.SprintInput(false);
    }

    private void EnterIdleAnimation()
    {
        ResolveReferences();
        if (playerAnimator == null)
            return;

        playerAnimator.speed = animatorSpeedCaptured && animatorSpeedBeforeHold > 0.001f
            ? animatorSpeedBeforeHold
            : 1f;

        ResetLocomotionParameters();

        // Jump directly to a known idle/grounded state when the player started the
        // conversation while running, jumping, or falling. After this call the Animator
        // continues playing the idle loop normally instead of being frozen on one frame.
        if (!TryPlayKnownIdleState())
        {
            // If this Animator Controller uses different state names, its locomotion
            // parameters still receive an idle configuration and can transition naturally.
            playerAnimator.Update(0.05f);
            ResetLocomotionParameters();
        }
        else
        {
            playerAnimator.Update(0f);
        }
    }

    private bool TryPlayKnownIdleState()
    {
        if (playerAnimator == null)
            return false;

        string[] idleStateCandidates =
        {
            "Base Layer.Grounded.Idle Walk Run Blend",
            "Base Layer.Idle Walk Run Blend",
            "Base Layer.Grounded.Blend Tree",
            "Base Layer.Grounded",
            "Grounded.Idle Walk Run Blend",
            "Idle Walk Run Blend",
            "Grounded.Blend Tree",
            "Grounded",
            "Blend Tree",
            "Base Layer.Idle",
            "Idle"
        };

        for (int i = 0; i < idleStateCandidates.Length; i++)
        {
            int hash = Animator.StringToHash(idleStateCandidates[i]);
            if (!playerAnimator.HasState(0, hash))
                continue;

            playerAnimator.CrossFadeInFixedTime(hash, 0.08f, 0, 0f);
            return true;
        }

        return false;
    }

    private void ResetLocomotionParameters()
    {
        if (playerAnimator == null)
            return;

        SetFloatIfPresent("Speed", 0f);
        SetFloatIfPresent("MotionSpeed", 0f);
        SetFloatIfPresent("VerticalVelocity", 0f);
        SetBoolIfPresent("Jump", false);
        SetBoolIfPresent("FreeFall", false);
        SetBoolIfPresent("Grounded", true);
    }

    private void SetFloatIfPresent(string parameterName, float value)
    {
        AnimatorControllerParameter[] parameters = playerAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Float)
            {
                playerAnimator.SetFloat(parameterName, value);
                return;
            }
        }
    }

    private void SetBoolIfPresent(string parameterName, bool value)
    {
        AnimatorControllerParameter[] parameters = playerAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            AnimatorControllerParameter parameter = parameters[i];
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Bool)
            {
                playerAnimator.SetBool(parameterName, value);
                return;
            }
        }
    }

    private void ResolveReferences()
    {
        if (thirdPersonController == null)
            thirdPersonController = GetComponent<ThirdPersonController>();

        if (starterInputs == null)
            starterInputs = GetComponent<StarterAssetsInputs>();

        if (starterInputs == null && thirdPersonController != null)
            starterInputs = thirdPersonController.GetComponent<StarterAssetsInputs>();

        if (starterInputs == null)
            starterInputs = FindFirstObjectByType<StarterAssetsInputs>();

        if (thirdPersonController == null && starterInputs != null)
            thirdPersonController = starterInputs.GetComponent<ThirdPersonController>();

        if (playerAnimator == null)
            playerAnimator = FindPlayerAnimator();

    }

    private Animator FindPlayerAnimator()
    {
        if (thirdPersonController != null)
        {
            Animator[] childAnimators = thirdPersonController.GetComponentsInChildren<Animator>(true);
            Animator fallback = null;

            for (int i = 0; i < childAnimators.Length; i++)
            {
                Animator animator = childAnimators[i];
                if (animator == null)
                    continue;

                if (fallback == null)
                    fallback = animator;

                if (animator.runtimeAnimatorController != null)
                    return animator;
            }

            if (fallback != null)
                return fallback;
        }

        Animator[] allAnimators = Resources.FindObjectsOfTypeAll<Animator>();
        Transform playerRoot = thirdPersonController != null
            ? thirdPersonController.transform.root
            : transform.root;
        Animator sceneFallback = null;

        for (int i = 0; i < allAnimators.Length; i++)
        {
            Animator animator = allAnimators[i];
            if (animator == null || !animator.gameObject.scene.IsValid() ||
                animator.gameObject.scene != gameObject.scene)
                continue;

            if (sceneFallback == null && animator.runtimeAnimatorController != null)
                sceneFallback = animator;

            if (animator.transform.root == playerRoot && animator.runtimeAnimatorController != null)
                return animator;
        }

        return sceneFallback;
    }
}
