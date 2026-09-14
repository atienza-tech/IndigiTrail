using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Invisible correct-click area placed over one of the two comparison images.
/// Two hotspot instances share each difference ID: one on the left image and one
/// on the right image. Correct areas remain invisible until found.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpotCulturalDifferenceHotspot :
    MonoBehaviour,
    IPointerClickHandler
{
    [SerializeField] private int differenceId;
    [SerializeField] private SpotCulturalDifferencesSideQuest sideQuest;
    [SerializeField] private GameObject foundMarker;

    public int DifferenceId => differenceId;

    private void Awake()
    {
        if (foundMarker != null)
            foundMarker.SetActive(false);
    }

    public void Configure(
        SpotCulturalDifferencesSideQuest manager,
        int id,
        GameObject marker)
    {
        sideQuest = manager;
        differenceId = id;
        foundMarker = marker;
    }

    public void ApplyFoundState(bool found)
    {
        if (foundMarker != null)
            foundMarker.SetActive(found);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (sideQuest == null)
            return;

        sideQuest.TryFindDifference(differenceId);
    }
}
