using UnityEngine;

public class InstructionUI : MonoBehaviour
{
    [SerializeField] private GameObject instructionPanel;

    public void ShowInstruction()
    {
        instructionPanel.SetActive(true);
    }

    public void HideInstruction()
    {
        instructionPanel.SetActive(false);
    }
}