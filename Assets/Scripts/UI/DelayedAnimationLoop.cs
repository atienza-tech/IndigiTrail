
using System.Collections;
using UnityEngine;

public class DelayedAnimationLoop : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private Animator animator;
    [SerializeField] private AnimationClip animationClip;
    [SerializeField] private string stateName = "HumanM@Talk01";

    [Header("Loop Settings")]
    [SerializeField] private float loopDelay = 2f;

    private IEnumerator Start()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null || animationClip == null)
        {
            Debug.LogError("Animator or Animation Clip is missing.");
            yield break;
        }

        while (true)
        {
            // Restart animation from the beginning
            animator.Play(stateName, 0, 0f);

            // Wait for the animation to finish
            yield return new WaitForSeconds(animationClip.length);

            // Pause before repeating
            yield return new WaitForSeconds(loopDelay);
        }
    }
}
