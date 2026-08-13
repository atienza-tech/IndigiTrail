using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class ReponseInfos 
{
    public string reponse;

    public bool selected;
    public bool visible;
    public ReponseInfos()
    {
        reponse = "";
        selected = false;
        visible = false;
    }

}

[System.Serializable]
public class QuestionsInfos 
{
    public string name;
    public string question;

    public bool withImage = false;
    public string pathImage="";
    public Sprite texture;
    public int reponsesVisibles = 4;
    public bool reponseUnique = true;

    public string pathClip="";
    public AudioClip clipReponse;


    public List<ReponseInfos> mauvaisesReponses = new List<ReponseInfos>();
    public List<ReponseInfos> bonnesReponses= new List<ReponseInfos>();

}
