using UnityEngine;

public class BookHoverHighlight : MonoBehaviour
{
    [SerializeField] private GameObject highlightObject;
    [SerializeField] private GameObject instructionPanel;

    private void Start()
    {
        if (highlightObject != null)
            highlightObject.SetActive(false);
    }

    private void OnMouseEnter()
    {
        // Huwag mag-highlight habang wala pa ang instruction
        if (instructionPanel == null || !instructionPanel.activeSelf)
            return;

        if (highlightObject != null)
            highlightObject.SetActive(true);
    }

    private void OnMouseExit()
    {
        if (highlightObject != null)
            highlightObject.SetActive(false);
    }
}