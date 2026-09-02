using StarterAssets;
using UnityEngine;

/// <summary>
/// Plays a subtle random shoe-on-ground clip from
/// ThirdPersonController.FootstepAudioClips using the existing OnFootstep animation event.
///
/// The installer leaves ThirdPersonController.AudioFootsteps null to avoid double playback.
/// </summary>
[DisallowMultipleComponent]
public sealed class IndigiTrailFootstepVariationPlayer : MonoBehaviour
{
    [SerializeField] private ThirdPersonController controller;
    [SerializeField] private AudioSource footstepSource;

    [Header("Subtle Shoe Footsteps")]
    [SerializeField, Range(0f, 1f)] private float baseVolume = 0.30f;
    [SerializeField, Range(0f, 0.20f)] private float volumeVariation = 0.025f;
    [SerializeField, Range(0f, 0.12f)] private float pitchVariation = 0.020f;

    private int lastClipIndex = -1;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponent<ThirdPersonController>();

        if (footstepSource == null)
            footstepSource = GetComponent<AudioSource>();
    }

    private void OnFootstep(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight <= 0.5f)
            return;

        if (controller == null || footstepSource == null)
            return;

        AudioClip[] clips = controller.FootstepAudioClips;

        if (clips == null || clips.Length == 0)
            return;

        int index = PickNonRepeatingIndex(clips.Length);
        AudioClip clip = clips[index];

        if (clip == null)
            return;

        footstepSource.pitch =
            1f + Random.Range(-pitchVariation, pitchVariation);

        float volume =
            Mathf.Clamp01(
                baseVolume +
                Random.Range(-volumeVariation, volumeVariation));

        footstepSource.PlayOneShot(clip, volume);
    }

    private int PickNonRepeatingIndex(int count)
    {
        if (count <= 1)
        {
            lastClipIndex = 0;
            return 0;
        }

        int index = Random.Range(0, count);

        if (index == lastClipIndex)
            index = (index + Random.Range(1, count)) % count;

        lastClipIndex = index;
        return index;
    }
}
