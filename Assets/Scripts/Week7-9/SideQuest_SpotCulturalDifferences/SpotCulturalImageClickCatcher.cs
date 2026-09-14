using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Receives image clicks that were not intercepted by a correct-difference hotspot.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpotCulturalImageClickCatcher :
    MonoBehaviour,
    IPointerClickHandler
{
    [SerializeField] private SpotCulturalDifferencesSideQuest sideQuest;

    public void Configure(SpotCulturalDifferencesSideQuest manager)
    {
        sideQuest = manager;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (sideQuest != null)
            sideQuest.RegisterIncorrectClick();
    }
}
