using UnityEngine;
using UnityEngine.UI;


public class PageQuestion : MonoBehaviour
{ 
    public TimerQuestion timer;
    public Text question;
    public GameObject parent;
    public  GameObject Reponses;
   // public GameObject prefabReponses;
    public Button nextButton;
    public Image image;


  
    public void InitQuestion(string questiontxt)
    {
        question.text = questiontxt;
    }

    public void InitTimer()
    {
        timer.Reset(parent);
    }

    public void InitImage(Sprite tex)
    {
        image.gameObject.SetActive(true);
        image.sprite = tex;
    }


    public void ResetImage()
    {
        image.gameObject.SetActive(false);
    }
    public void InitBonneReponse(GameObject prefabReponse, string txt)
    {
 
        GameObject gao = Instantiate(prefabReponse);
        CorrectionAnswers correction = gao.GetComponent<CorrectionAnswers>();

     
        Text TxtReponse = correction.texte;
        if (TxtReponse != null)
        {
            TxtReponse.text = txt;
        }
        else
            Debug.Log(" pas trouvé le champs reponse !!");

        gao.transform.SetParent(parent.transform);

    }

    public void InitMauvaiseReponse(GameObject prefabReponse, string txt)
    {
        
        GameObject gao = Instantiate(prefabReponse);
        CorrectionAnswers correction = gao.GetComponent<CorrectionAnswers>();

        Text TxtReponse = correction.texte;
         if (TxtReponse != null)
        {
            TxtReponse.text = txt;
        }
        else
            Debug.Log(" pas trouvé le champs reponse !!");
        gao.transform.SetParent(parent.transform);
    }


    public void ResetReponses()
    {
        foreach (Transform child in parent.transform)
        {
            Destroy(child.gameObject);
        }

    }

    public void Melanger(bool unique)
    {

        ToggleGroup groupe = parent.GetComponent<ToggleGroup>();
        Toggle[] lestransforms = parent.GetComponentsInChildren<Toggle>();
        int nb = lestransforms.Length;

        for (int i =0;i<nb;i++)
        {
            int indexAlea = (int)(Random.value * nb);
            lestransforms[i].transform.SetSiblingIndex(indexAlea);
            if(unique) lestransforms[i].group = groupe;
        }

    }

}
