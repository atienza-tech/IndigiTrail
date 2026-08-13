using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public class ResultatManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Text resultatText;

    [Header("Result")]
    public int valeurRes = 100;

    [SerializeField] private int levelValid = 70;
    [SerializeField] private int valeur = 0;

    [Header("Week 2 Gameplay")]
    [SerializeField] private GameObject quizRoot;
    [SerializeField] private GameObject objectivePanel;

    [SerializeField] private ThirdPersonController thirdPersonController;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;

    private void Start()
    {
        ComputeResultat();
    }

    private void ComputeResultat()
    {
        valeur = 0;
        StartCoroutine(ShowResultat());
    }

    private IEnumerator ShowResultat()
    {
        yield return new WaitForSeconds(0.4f);

        while (valeur < valeurRes)
        {
            valeur += (int)(100f * Time.deltaTime);

            if (valeur > levelValid)
                resultatText.color = Color.green;

            resultatText.text = valeur + " %";

            yield return new WaitForSeconds(0.05f);
        }

        resultatText.text = valeurRes + " %";
    }

    // Tawagin ng Finish Button
    public void Finish()
    {
        // Itago ang buong quiz UI
        if (quizRoot != null)
            quizRoot.SetActive(false);

        // Ipakita ang objectives
        if (objectivePanel != null)
            objectivePanel.SetActive(true);

        // Enable player movement
        if (thirdPersonController != null)
            thirdPersonController.enabled = true;

        if (starterAssetsInputs != null)
            starterAssetsInputs.enabled = true;

        // Lock cursor para bumalik sa gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Debug.Log("Week 2 gameplay started.");
    }
}