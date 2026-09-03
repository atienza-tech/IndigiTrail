using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reliably hides the top-right Pause UI while the HomeHub menu owns the camera.
/// It uses CanvasGroup visibility rather than disabling the Pause Button GameObject,
/// so other HUD scripts can continue finding/updating the button without reviving it.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(32000)]
public sealed class IndigiTrailHomeHubPauseUIVisibility : MonoBehaviour
{
    private readonly List<TargetState> targets = new List<TargetState>();
    private bool holdingHidden;

    private sealed class TargetState
    {
        public GameObject gameObject;
        public CanvasGroup group;
        public float originalAlpha;
        public bool originalInteractable;
        public bool originalBlocksRaycasts;
        public bool captured;
    }

    public void HideAndHold()
    {
        holdingHidden = true;
        FindAndCaptureTargets();
        ApplyHidden();
    }

    public void Restore()
    {
        holdingHidden = false;

        for (int i = 0; i < targets.Count; i++)
        {
            TargetState state = targets[i];

            if (state == null ||
                state.group == null ||
                !state.captured)
            {
                continue;
            }

            state.group.alpha =
                state.originalAlpha;

            state.group.interactable =
                state.originalInteractable;

            state.group.blocksRaycasts =
                state.originalBlocksRaycasts;
        }

        targets.Clear();
    }

    private void LateUpdate()
    {
        if (!holdingHidden)
            return;

        // Catch pause UI/fade objects that are generated one or two frames later.
        FindAndCaptureTargets();
        ApplyHidden();
    }

    private void FindAndCaptureTargets()
    {
        Button[] buttons =
            Resources.FindObjectsOfTypeAll<Button>();

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button =
                buttons[i];

            if (!IsUsableSceneObject(button))
                continue;

            if (IsPauseButton(button))
            {
                Capture(button.gameObject);

                Transform parent =
                    button.transform.parent;

                if (parent != null)
                {
                    Transform fade =
                        parent.Find(
                            "__IndigiTrailPauseButtonFade");

                    if (fade != null)
                        Capture(fade.gameObject);
                }
            }
        }

        Graphic[] graphics =
            Resources.FindObjectsOfTypeAll<Graphic>();

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic =
                graphics[i];

            if (!IsUsableSceneObject(graphic))
                continue;

            string lowerName =
                graphic.gameObject.name.ToLowerInvariant();

            if (lowerName.Contains("pause"))
                Capture(graphic.gameObject);
        }

        TMP_Text[] texts =
            Resources.FindObjectsOfTypeAll<TMP_Text>();

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text =
                texts[i];

            if (!IsUsableSceneObject(text))
                continue;

            string content =
                (text.text ?? string.Empty).Trim();

            if (content == "||" ||
                content == "❚❚" ||
                content == "Ⅱ")
            {
                Button ownerButton =
                    text.GetComponentInParent<Button>(true);

                if (ownerButton != null)
                    Capture(ownerButton.gameObject);
            }
        }
    }

    private static bool IsUsableSceneObject(
        Component component)
    {
        if (component == null ||
            component.gameObject == null ||
            !component.gameObject.scene.IsValid())
        {
            return false;
        }

        return
            component.gameObject.scene ==
            UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    }

    private static bool IsPauseButton(
        Button button)
    {
        if (button == null)
            return false;

        string lowerName =
            button.gameObject.name.ToLowerInvariant();

        if (lowerName.Contains("pause"))
            return true;

        TMP_Text text =
            button.GetComponentInChildren<TMP_Text>(true);

        if (text == null)
            return false;

        string content =
            (text.text ?? string.Empty).Trim();

        return
            content == "||" ||
            content == "❚❚" ||
            content == "Ⅱ";
    }

    private void Capture(
        GameObject target)
    {
        if (target == null)
            return;

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] != null &&
                targets[i].gameObject == target)
            {
                return;
            }
        }

        CanvasGroup group =
            target.GetComponent<CanvasGroup>();

        if (group == null)
            group = target.AddComponent<CanvasGroup>();

        TargetState state =
            new TargetState
            {
                gameObject = target,
                group = group,
                originalAlpha = group.alpha,
                originalInteractable = group.interactable,
                originalBlocksRaycasts = group.blocksRaycasts,
                captured = true
            };

        targets.Add(state);
    }

    private void ApplyHidden()
    {
        for (int i = 0; i < targets.Count; i++)
        {
            TargetState state =
                targets[i];

            if (state == null ||
                state.group == null)
            {
                continue;
            }

            state.group.alpha = 0f;
            state.group.interactable = false;
            state.group.blocksRaycasts = false;
        }
    }
}
