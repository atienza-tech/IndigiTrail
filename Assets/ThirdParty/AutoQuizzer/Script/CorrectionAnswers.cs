using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class CorrectionAnswers : MonoBehaviour
{
    public Text texte;
    public Sprite answerOk;
    public Sprite answerKo;

    public Color colorOk = Color.white;
    public Color colorKo = Color.white;
    public Image imageCorrection;
    public Image imageBackground;

    public bool mCorrectEnCoursOk;

    public TypeCorrection correction = TypeCorrection._Animation;



    void Start()
    {
        if(correction == TypeCorrection._Animation)
        {
            if (imageCorrection == null)
                Debug.Log(" imageCorrection is null");
        }
        if (correction == TypeCorrection._Color)
        {
            if (imageBackground == null)
                Debug.Log(" imageBackground is null");
        }

       /* Toggle repToggle = GetComponent<Toggle>();
        if(repToggle)
        {
            repToggle.isOn = false;
        }*/
    }


    [ContextMenu("Correct")]
    public void Correct()
    {
        if (correction == TypeCorrection._Animation)
        {
            imageCorrection.color = colorOk;
            imageCorrection.sprite = answerOk;
            StartCoroutine("animationResultat");
        }
        if (correction == TypeCorrection._Color)
        {
            imageBackground.color = colorOk;
        }
    }

    [ContextMenu("Incorrect")]
    public void Incorrect()
    {
        if (correction == TypeCorrection._Animation)
        {
            imageCorrection.color = colorKo;
            imageCorrection.sprite = answerKo;

            StartCoroutine("animationResultat");
        }
        if (correction == TypeCorrection._Color)
        {
            imageBackground.color = colorKo;
        }
    }


    IEnumerator animationResultat()
    {
        mCorrectEnCoursOk = true;
        yield return new WaitForSeconds(0.2f);
        float temps = 0.5f;
        float timer = 0.0f;

        while (timer < temps)
        {
            timer += Time.deltaTime;
            imageCorrection.fillAmount = timer * 2.0f;
            yield return new WaitForEndOfFrame();
        }
        mCorrectEnCoursOk = false;
        yield return null;
    }

    public enum TypeCorrection { _Color,_Animation};
}
