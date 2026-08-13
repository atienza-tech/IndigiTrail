
using System.Collections.Generic;
using UnityEngine;

public class QuizzInfos : ScriptableObject
{
    public GameObject prefabWindow;
    public GameObject prefabManagers;
    public GameObject prefabResultat;
    public GameObject prefabAnswers;

    public PageQuestion thePage;
    public string nameQuizz;
    public int tempsReponse;

    public bool limiteTemps;
    public bool noResultat;
    public bool resultatEnContinu;
    public bool resultatFin;

   
    public List<QuestionsInfos> myquizz = new List<QuestionsInfos>();


    public void Init(bool all)
    {
        
        foreach(QuestionsInfos infos in myquizz)
        {
            foreach(ReponseInfos rep in infos.bonnesReponses)
            {
                rep.selected = false;
            }
            foreach (ReponseInfos rep in infos.mauvaisesReponses)
            {
                rep.selected = false;
                if(all) rep.visible = false;
            }
        }

    }


    public void ResetAnswers(int index, string s)
    {
        foreach (ReponseInfos rep in myquizz[index].mauvaisesReponses)
        {
            if (rep.reponse == s)
            {
                rep.visible = true;
            }
        }
    }
}
