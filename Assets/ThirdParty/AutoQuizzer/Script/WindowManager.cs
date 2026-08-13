using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class WindowManager : MonoBehaviour
{
    [SerializeField]
    private int currentPage = 0;


    private bool mCorrectEnCoursOk = false;
    private bool mCorrectEnCoursKo = false;

    public Sprite imageReponseOk;
    public Sprite imageReponseKo1;
    public Sprite imageReponseKo2;


    public QuizzInfos quizzInfos;
    
    [SerializeField]
    private PageQuestion page = null;

    public ResultatManager result;

    public Mode etat = Mode._Question;

    public int nbBonneReponse = 0;
    public int nbQuestions;


    bool bCorriger = false;

    public AudioSource sourceAudio;

    public GameObject canvasGao;

    [Header("No Answer Warning")]
    public GameObject warningPanel;
    private bool bypassWarning = false;
 
    void Start ()
    {    
        nbBonneReponse = 0; 
        nbQuestions = quizzInfos.myquizz.Count;

        if(sourceAudio == null)
        {
            sourceAudio = GetComponent<AudioSource>();
        }

        if (canvasGao == null)
        {
            canvasGao = GameObject.Find("Canvas");
            if(canvasGao == null )
            {
                canvasGao = new GameObject("Canvas");
                canvasGao.AddComponent<Canvas>();
            }
        }

        if (page == null)
        {
            page = canvasGao.GetComponentInChildren<PageQuestion>();
            
        }
        if (page) page.nextButton.onClick.AddListener(pageNext);


        quizzInfos.Init(false);

    }

private bool HasSelectedAnswer()
{
    Debug.Log("HasSelectedAnswer() called");

    if (page == null)
    {
        Debug.LogError("PageQuestion is NULL!");
        return false;
    }

    if (page.parent == null)
    {
        Debug.LogError("Page.parent is NULL!");
        return false;
    }

    Toggle[] toggles = page.parent.GetComponentsInChildren<Toggle>();
    Debug.Log("Toggle Count: " + toggles.Length);

    foreach (Toggle t in toggles)
    {
        if (t.isOn)
            return true;
    }

    return false;
}
    public void StayOnQuestion(){if(warningPanel)warningPanel.SetActive(false);}
    public void ProceedWithoutAnswer()
    {
        // Called by timer or by the Proceed button.
        // If an answer is already selected, save it before moving on.
        if (etat == Mode._Question && HasSelectedAnswer())
        {
            saveResultatPage();
        }

        bypassWarning = true;

        if (warningPanel)
            warningPanel.SetActive(false);

        pageNext();
    }

    public void pageNext()
    {
        if(!bypassWarning && etat==Mode._Question && !HasSelectedAnswer()){
            if(warningPanel){warningPanel.SetActive(true);return;}
        }
        bypassWarning=false;
        if ((currentPage == quizzInfos.myquizz.Count - 1) && (quizzInfos.resultatFin == true))
        {
            if (etat == Mode._Question)
            {
                saveResultatPage();
                etat = Mode._Correction;
                currentPage = -1;
            }
            else
            {
                // on a fini  ==> resultat
                ShowBilan();
                return;
            }
        }
        

        if (currentPage < quizzInfos.myquizz.Count)
        {
            if (etat == Mode._Question) saveResultatPage();
            if (quizzInfos.resultatEnContinu && bCorriger == false)
            {
                ShowCorrection();
            }
            else
            {
                if (currentPage < quizzInfos.myquizz.Count - 1)
                {
                    ShowNewPage();
                    if (etat == Mode._Correction) StartCoroutine("AfficherCorrection");
                    else
                    {
                        if(quizzInfos.limiteTemps== true)
                            page.timer.SetActif(true);
                    }
                }
                else
                {
                    // on a fini  ==> resultat
                    ShowBilan();
                }
            }     
        } 
    }


    void ShowNewPage()
    {    
        currentPage++;

        bCorriger = false;

        if (mCorrectEnCoursKo) StopCoroutine("animationResultatKo");
        if (mCorrectEnCoursOk) StopCoroutine("animationResultatOk");

        page.InitQuestion(quizzInfos.myquizz[currentPage].question);

        if(quizzInfos.limiteTemps)
        {
            page.InitTimer();
        }
        if (quizzInfos.myquizz[currentPage].withImage)
        {
            page.InitImage(quizzInfos.myquizz[currentPage].texture);
        }
        else
            page.ResetImage();

        //supprimer les ancienne reponses
        page.ResetReponses();

        int nbBonneReponse = quizzInfos.myquizz[currentPage].bonnesReponses.Count;
        if (nbBonneReponse == 1)
            quizzInfos.myquizz[currentPage].reponseUnique = true;
        else
            quizzInfos.myquizz[currentPage].reponseUnique = false;

        for (int j = 0; j < nbBonneReponse; j++)
        {

            page.InitBonneReponse(quizzInfos.prefabAnswers, quizzInfos.myquizz[currentPage].bonnesReponses[j].reponse);
        }
        if (etat == Mode._Question)
        {
            int nbReponse = quizzInfos.myquizz[currentPage].bonnesReponses.Count;
            int nbMauvaiseReponse = quizzInfos.myquizz[currentPage].reponsesVisibles - nbReponse;

            int size = quizzInfos.myquizz[currentPage].mauvaisesReponses.Count;
            List<string> listeReponse = new List<string>(size);
            for (int index = 0; index < size; index++)
            {
                listeReponse.Add(quizzInfos.myquizz[currentPage].mauvaisesReponses[index].reponse);
            }

            for (int j = 0; j < nbMauvaiseReponse; j++)
            {
                int rand = (int)(Random.value * listeReponse.Count);
                quizzInfos.ResetAnswers(currentPage, listeReponse[rand]);
                page.InitMauvaiseReponse(quizzInfos.prefabAnswers, listeReponse[rand]);
                listeReponse.RemoveAt(rand);
            }
        }
        else
        {
            for (int j = 0; j < quizzInfos.myquizz[currentPage].mauvaisesReponses.Count; j++)
            {
                if(quizzInfos.myquizz[currentPage].mauvaisesReponses[j].visible)
                    page.InitMauvaiseReponse(quizzInfos.prefabAnswers, quizzInfos.myquizz[currentPage].mauvaisesReponses[j].reponse);
            }
        }
     
        page.Melanger(quizzInfos.myquizz[currentPage].reponseUnique);

    }

    void ShowBilan()
{
    // Since quizzes are now handled on the website,
    // simply close the quiz UI and end the quiz.

    canvasGao.SetActive(false);

    page.gameObject.SetActive(false);

    Debug.Log("Quiz finished.");

    return;
}
   

    void saveResultatPage()
    {
        //recuperer les reponses choisies   
        Toggle[] toggles = page.parent.GetComponentsInChildren<Toggle>();

        foreach (Toggle t in toggles)
        {
            if (t.isOn)
            {
                CorrectionAnswers correction = t.gameObject.GetComponent<CorrectionAnswers>();
                Text TxtReponse = correction.texte;
                selectedReponse(TxtReponse.text);            
            }
        }
    }

    bool isBonneReponse(string reponse)
    {
        for(int i=0;i< quizzInfos.myquizz[currentPage].bonnesReponses.Count;i++)
        {
            if (quizzInfos.myquizz[currentPage].bonnesReponses[i].reponse == reponse)
                return true;
        }
        return false;
    }

    void  selectedReponse(string reponse)
    {   
        // dans les bonnes reponses 
        for (int i = 0; i < quizzInfos.myquizz[currentPage].bonnesReponses.Count; i++)
        {
            if (quizzInfos.myquizz[currentPage].bonnesReponses[i].reponse == reponse)
            {
                quizzInfos.myquizz[currentPage].bonnesReponses[i].selected = true;
                return;
            }
        }

        // dans les mauvaises reponses
        for (int i = 0; i < quizzInfos.myquizz[currentPage].mauvaisesReponses.Count; i++)
        {
            if (quizzInfos.myquizz[currentPage].mauvaisesReponses[i].reponse == reponse)
            {
                quizzInfos.myquizz[currentPage].mauvaisesReponses[i].selected = true;
                return;
            }
        }
    }


    IEnumerator AfficherCorrection()
    {   
        yield return new WaitForSeconds(0.2f);
        ShowCorrection();     
        yield return null;
    }

 
    void ShowCorrection()
    {    
        Toggle[] toggles = page.parent.GetComponentsInChildren<Toggle>();
        page.timer.Pause(true);
        page.timer.SetActif(false);

        bool correctAnswer = true;

        foreach (Toggle t in toggles)
        {
            CorrectionAnswers correction = t.gameObject.GetComponent<CorrectionAnswers>();
            Text TxtReponse = correction.texte;
            selectAnswers(t, TxtReponse.text);
            t.interactable = false;

            if (t.isOn)
            {
                if (isBonneReponse(TxtReponse.text))
                {
                    correction.Correct();
                }
                else
                {
                    correction.Incorrect();
                    correctAnswer = false;
                }
            }
            else
            {
                if (isBonneReponse(TxtReponse.text))
                {
                    correction.Correct();
                  
                    correctAnswer = false;
                }
            }
        }

        bCorriger = true;

        //si fichier audio
        if( quizzInfos.myquizz[currentPage].clipReponse != null)
        {
            if(sourceAudio != null)
            {
                sourceAudio.clip = quizzInfos.myquizz[currentPage].clipReponse;
                sourceAudio.Play();
            }
        }

        if (correctAnswer == true)
            nbBonneReponse++;
    }


  
    void selectAnswers( Toggle t, string s)
    {
        
        foreach(ReponseInfos rep in quizzInfos.myquizz[currentPage].bonnesReponses)
        {
            if( rep.reponse == s && rep.selected)
            {
                t.isOn = true;
                return;
            }
        }
        foreach (ReponseInfos rep in quizzInfos.myquizz[currentPage].mauvaisesReponses)
        {
            if (rep.reponse == s && rep.selected)
            {
                t.isOn = true;
                return;
            }
        }
    }
  

    public enum Mode { _Question,_Correction, _Resultat};
}
