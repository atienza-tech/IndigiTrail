using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine.EventSystems;

public class QuizzEditor : EditorWindow
{
    Vector2 scrollPos;
    public QuizzInfos quizzInfos;
    private int viewIndex = 1;

    public WindowManager managerWindows;
    Texture[] icones;

    public GameObject canvasGao;

    int sizeBoutonHaut = 48;
    int sizeBouton = 24;

    public Object source;
    GUIStyle SectionNameStyle = new GUIStyle();
    GUIStyle errorStyle = new GUIStyle();


    private Color colorCorrect = new Color(0.5f, 0.8f, 0.5f);
    private Color colorWrong = new Color(0.47f, 0.69f,1.0f);


    public AudioClip clip;
    int selGridInt = 0;
    string[] selStrings = { "No correction", "Correction after each answer", "Correction at the end" };
    private string errorText = " ";

    [MenuItem("Window/AutoQuizzer %#Q")]
    static void Init()
    {
        EditorWindow.GetWindow(typeof(QuizzEditor));
        
    }

    void Awake()
    {
        icones = new Texture[6];
        icones[0] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/supprimer2.png");
        icones[1] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/importCSV.png");
        icones[2] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/save_csv.png");
        icones[3] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/add.png");
        icones[4] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/addred.png");
        icones[5] = (Texture)AssetDatabase.LoadAssetAtPath<Texture>("Assets/AutoQuizzer/Sprites/Images editor/newIcone.png");
  
        SectionNameStyle.fontSize = 20;
        SectionNameStyle.alignment = TextAnchor.UpperCenter;

        errorStyle.fontSize = 14;
        errorStyle.alignment = TextAnchor.UpperCenter;
        errorStyle.normal.textColor = Color.red;

        Verification();
        
    }

    void OnEnable()
    {
        Verification();
    }

    void Verification()
    {
        if (quizzInfos == null)
        {
            quizzInfos = AssetDatabase.LoadAssetAtPath("Assets/AutoQuizzer/DataQuizz/mon quizz.asset", typeof(QuizzInfos)) as QuizzInfos;
            if (quizzInfos == null) Debug.Log("quizzInfos is null");
        }
        GameObject gaoManagers = GameObject.Find("Managers");
        if (gaoManagers == null)
        {
            GameObject gao = Instantiate(quizzInfos.prefabManagers);
            gao.name = "Managers";
            if (managerWindows == null) managerWindows = gao.GetComponent<WindowManager>();

        }
        else
        {
            if (managerWindows == null) managerWindows = gaoManagers.GetComponent<WindowManager>();
        }

        if (canvasGao == null)
        {
            canvasGao = GameObject.Find("Canvas");
            if (canvasGao == null)
            {
                canvasGao = Instantiate(Resources.Load("Canvas")) as GameObject;
                canvasGao.name = "Canvas";


            }
        }
        if (FindObjectOfType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    void OnGUI()
    {

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos,false, false);
        GUILayout.BeginHorizontal();
        GUILayout.Label(" -- Auto quizzer v1.0 -- ", SectionNameStyle);

        
      

        if (GUILayout.Button(new GUIContent(icones[5], "New quizz"), GUILayout.Width(sizeBoutonHaut), GUILayout.Height(sizeBoutonHaut)))
        {
            NouveauQuizz("");
        }

        if (GUILayout.Button(new GUIContent(icones[1], "Import CSV"), GUILayout.Width(sizeBoutonHaut), GUILayout.Height(sizeBoutonHaut)))
        {

            ImporterCSV();
        }

        if (GUILayout.Button(new GUIContent(icones[2], "Export CSV"), GUILayout.Width(sizeBoutonHaut), GUILayout.Height(sizeBoutonHaut)))
        {
            ExporterCSV();
        }

        if (GUILayout.Button(new GUIContent(icones[3], "Add a question"), GUILayout.Width(sizeBoutonHaut), GUILayout.Height(sizeBoutonHaut)))
        {
            AddQuestion(" it's a question ?", "QCM", 4,"","");
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(5);

        //le scriptable object
        EditorGUI.BeginChangeCheck();
        source = EditorGUILayout.ObjectField("ScriptableObject quiz", source, typeof(Object), true);
        if (EditorGUI.EndChangeCheck())
        {
            viewIndex = 0;
            quizzInfos = source as QuizzInfos;
        }

        if (quizzInfos != null && quizzInfos.myquizz != null)
        {
             //parametre quizz
             quizzInfos.nameQuizz = EditorGUILayout.TextField("Quiz name", quizzInfos.nameQuizz, GUILayout.Height(sizeBouton));

            quizzInfos.limiteTemps = EditorGUILayout.Toggle("Time limit", quizzInfos.limiteTemps);
            if (quizzInfos.limiteTemps)
            {
                quizzInfos.tempsReponse = EditorGUILayout.IntField("Response time limit:", quizzInfos.tempsReponse, GUILayout.Height(sizeBouton));
            }


            //Correction
            GUILayout.Label("-- Correction --");     
            selGridInt = GUILayout.SelectionGrid(selGridInt, selStrings, 1, EditorStyles.radioButton);
            
            switch(selGridInt)
            {
                case 0:
                {
                    quizzInfos.noResultat = true;
                    quizzInfos.resultatEnContinu = false;
                    quizzInfos.resultatFin = false;
                    break;
                }
                case 1:
                {
                    quizzInfos.noResultat = false;
                    quizzInfos.resultatEnContinu = true;
                    quizzInfos.resultatFin = false;
                    break;
                }
                case 2:
                {
                    quizzInfos.noResultat = false;
                    quizzInfos.resultatEnContinu = false;
                    quizzInfos.resultatFin = true;
                    break;
                }
                default:
                {
                    quizzInfos.noResultat = true;
                    quizzInfos.resultatEnContinu = false;
                    quizzInfos.resultatFin = false;
                    break;
                }
            }

       
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            // modifier la question courante
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Prev", GUILayout.ExpandWidth(false), GUILayout.Height(sizeBouton)))
            {
                if (viewIndex > 1)
                    viewIndex--;
            }
            GUILayout.Space(5);
            if (GUILayout.Button("Next", GUILayout.ExpandWidth(false), GUILayout.Height(sizeBouton)))
            {
                if (viewIndex < quizzInfos.myquizz.Count)
                {
                    viewIndex++;
                }
            }
          
            GUILayout.Space(5);

            EditorGUILayout.LabelField("", " Question ", SectionNameStyle, GUILayout.ExpandWidth(false),GUILayout.Width(100), GUILayout.Height(sizeBouton));//GUILayout.Width(100)
            viewIndex = Mathf.Clamp(EditorGUILayout.IntField("", viewIndex, SectionNameStyle, GUILayout.ExpandWidth(false), GUILayout.Width(30), GUILayout.Height(sizeBouton)), 1, quizzInfos.myquizz.Count);// GUILayout.Width(30),

        
            EditorGUILayout.LabelField( "", "/" + quizzInfos.myquizz.Count.ToString(), SectionNameStyle, GUILayout.ExpandWidth(false), GUILayout.Width(30), GUILayout.Height(sizeBouton));

           
            GUILayout.EndHorizontal();

            GUILayout.Space(20);
            //question current
            if (quizzInfos.myquizz.Count > 0)
            {

                GUILayout.BeginHorizontal();
                quizzInfos.myquizz[viewIndex - 1].question = EditorGUILayout.TextField("Question :", quizzInfos.myquizz[viewIndex - 1].question as string, GUILayout.Height(sizeBouton));

                //supprimer question
                if (GUILayout.Button(new GUIContent(icones[0], "Delete question"), GUILayout.Width(sizeBouton), GUILayout.Height(sizeBouton)))
                {
                    SupprimerQuestion();

                }
                GUILayout.EndHorizontal();


                if (viewIndex > 0)
                {
                    // reponse unique
                    quizzInfos.myquizz[viewIndex - 1].reponseUnique = EditorGUILayout.Toggle("Single answer", quizzInfos.myquizz[viewIndex - 1].reponseUnique);
                    //question avec image
                    quizzInfos.myquizz[viewIndex - 1].withImage = EditorGUILayout.Toggle("With image", quizzInfos.myquizz[viewIndex - 1].withImage);
                    if (quizzInfos.myquizz[viewIndex - 1].withImage)
                    {
                        EditorGUI.BeginChangeCheck();
                        quizzInfos.myquizz[viewIndex - 1].texture = (Sprite)EditorGUILayout.ObjectField("Image", quizzInfos.myquizz[viewIndex - 1].texture, typeof(Sprite), false);
                        if (EditorGUI.EndChangeCheck())
                        {
                            string assetPath = AssetDatabase.GetAssetPath(quizzInfos.myquizz[viewIndex - 1].texture);
                           
                            quizzInfos.myquizz[viewIndex - 1].pathImage = assetPath.Replace("Assets/", "");
                        }
                    }


                    quizzInfos.myquizz[viewIndex - 1].reponsesVisibles = EditorGUILayout.IntField("Number of responses", quizzInfos.myquizz[viewIndex - 1].reponsesVisibles, GUILayout.Height(sizeBouton));

                    EditorGUI.BeginChangeCheck();
                    quizzInfos.myquizz[viewIndex - 1].clipReponse = (AudioClip) EditorGUILayout.ObjectField("Audio answer", quizzInfos.myquizz[viewIndex - 1].clipReponse, typeof(AudioClip), true);
                    if (EditorGUI.EndChangeCheck())
                    {
                        string assetPath = AssetDatabase.GetAssetPath(quizzInfos.myquizz[viewIndex - 1].clipReponse);

                        quizzInfos.myquizz[viewIndex - 1].pathClip = assetPath.Replace("Assets/", "");
                    }

                        //bouton ajouter bonne reponse et mauvaise reponse
                        GUILayout.Space(10);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(" - Correct answers", EditorStyles.boldLabel, GUILayout.ExpandWidth(false));//GUILayout.ExpandWidth(false)
                    if (GUILayout.Button(new GUIContent(icones[3], "Add a correct answer"), GUILayout.Width(sizeBouton), GUILayout.Height(sizeBouton)))
                    {
                        AddBonneReponse("answer ok");
                    }
                    GUILayout.EndHorizontal();
                    for (int j = 0; j < quizzInfos.myquizz[viewIndex - 1].bonnesReponses.Count; j++)
                    {
                        GUILayout.BeginHorizontal();

                        GUI.backgroundColor =colorCorrect;
                        quizzInfos.myquizz[viewIndex - 1].bonnesReponses[j].reponse = EditorGUILayout.TextArea(quizzInfos.myquizz[viewIndex - 1].bonnesReponses[j].reponse, GUILayout.Height(sizeBouton));
                        GUI.backgroundColor = Color.white;
                        if (GUILayout.Button(new GUIContent(icones[0], "Delete answer"), GUILayout.Width(sizeBouton), GUILayout.Height(sizeBouton)))
                        {
                            SupprimerBonneReponse(j);
                        }

                        GUILayout.EndHorizontal();

                    }
                   
                    GUILayout.Space(10);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(" - Wrong answers ", EditorStyles.boldLabel, GUILayout.ExpandWidth(false));
                    if (GUILayout.Button(new GUIContent(icones[4], "Add a wrong answer"), GUILayout.Width(sizeBouton), GUILayout.Height(sizeBouton)))
                    {
                        AddMauvaiseReponse(" answer ko");
                    }
                    GUILayout.EndHorizontal();
                    for (int j = 0; j < quizzInfos.myquizz[viewIndex - 1].mauvaisesReponses.Count; j++)
                    {
                        GUILayout.BeginHorizontal();
                        GUI.backgroundColor = colorWrong;
                        //stringReponse = EditorGUILayout.TextArea(stringReponse);
                        quizzInfos.myquizz[viewIndex - 1].mauvaisesReponses[j].reponse = EditorGUILayout.TextArea(quizzInfos.myquizz[viewIndex - 1].mauvaisesReponses[j].reponse, GUILayout.Height(sizeBouton));

                        GUI.backgroundColor = Color.white;
                        if (GUILayout.Button(new GUIContent(icones[0], "Delete answer"), GUILayout.Width(sizeBouton), GUILayout.Height(sizeBouton)))
                        {
                            SupprimerMauvaiseReponse(j);
                        }

                        GUILayout.EndHorizontal();

                    }

                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space();

            if (GUILayout.Button("Generate", GUILayout.ExpandWidth(true), GUILayout.Height(sizeBouton)))
            {
                Generate();
            }


        }
        else
            Debug.Log(" quizz infos is null");


        GUILayout.Label(errorText, errorStyle);

        EditorGUILayout.EndScrollView();
        if (GUI.changed)
        {
            EditorUtility.SetDirty(quizzInfos);
        }

    }


    void NouveauQuizz(string str)
    {
        viewIndex = 0;
        
      

        if (str.Equals(""))
        {
            quizzInfos = ScriptableObject.CreateInstance<QuizzInfos>();

            string nom = GetNewName();
            quizzInfos.nameQuizz = nom;
            AssetDatabase.CreateAsset(quizzInfos, "Assets/AutoQuizzer/DataQuizz/" + nom + ".asset");
            AssetDatabase.SaveAssets();
           
            source = quizzInfos;
        }
        else
        {
            string path = Application.dataPath + "/AutoQuizzer/DataQuizz/" + str + ".asset";
            if(File.Exists(path))
            {

                AssetDatabase.DeleteAsset("Assets/AutoQuizzer/DataQuizz/" + str + ".asset");
                
                //quizzInfos =  AssetDatabase.LoadAssetAtPath("Assets/DataQuizz/" + str + ".asset", typeof(QuizzInfos)) as QuizzInfos;
                quizzInfos = ScriptableObject.CreateInstance<QuizzInfos>();
                AssetDatabase.CreateAsset(quizzInfos, "Assets/AutoQuizzer/DataQuizz/" + str + ".asset");
                AssetDatabase.SaveAssets();
                quizzInfos.nameQuizz = str;
                source = quizzInfos;
            }
            else
            {
               
                quizzInfos = ScriptableObject.CreateInstance<QuizzInfos>();
                AssetDatabase.CreateAsset(quizzInfos, "Assets/AutoQuizzer/DataQuizz/" + str + ".asset");
                AssetDatabase.SaveAssets();
                quizzInfos.nameQuizz = str;
                source = quizzInfos;
            }
        }
      
       
    }
    
    public string GetNewName()
    {
        int index = 1;
        string name = "NewQuizz " + index;
        string path = Application.dataPath + "/AutoQuizzer/DataQuizz/" + name + ".asset";
        Debug.Log(" chemin : " + path);
        while (File.Exists(path))
        {
            index++;
            name = "NewQuizz " + index ;
            path = Application.dataPath + "/AutoQuizzer/DataQuizz/" + name + ".asset";
        }
        return name;
    }

    void ImporterCSV()
    {
        string path = EditorUtility.OpenFilePanel("Open csv file", "", "csv");
        if (path.Length != 0)
        {
            
            string[] allLignes = File.ReadAllLines(path);
           
            int numquestion = -1;
            viewIndex = 0;

            for (int i = 0; i < allLignes.Length; i++)
            {
                //Debug.Log(i + " ==> " + allLignes[i]);
                string[] ligne = allLignes[i].Split(';');

                if (i == 0)// 1ere ligne
                {
                    //nom du quizz  et timer
                    string timerstr = "-1";
                    if (ligne.Length > 1)
                    {
                        string nom = ligne[1];
                        NouveauQuizz(nom);
                    }
                    if (ligne.Length > 2) timerstr = ligne[2];
                   
                    int tempsTimer = -1;
                    bool res = int.TryParse(timerstr, out tempsTimer);
                    if (res)
                    {
                        if (tempsTimer > 0)
                        {
                            quizzInfos.limiteTemps = true;
                            quizzInfos.tempsReponse = tempsTimer;
                        }
                        else
                        {
                            quizzInfos.limiteTemps = false;
                        }
                    }
                    //type de correction
                    string typeCorrection = "0";
                    int typeCorrect = 0;
                    if (ligne.Length > 3) typeCorrection = ligne[3];
                    bool res2 = int.TryParse(typeCorrection, out typeCorrect);
                    
                    if (res2)
                    {
                        switch(typeCorrect)
                        {
                            case 0:
                            {
                               
                                quizzInfos.noResultat = true;
                                quizzInfos.resultatEnContinu = false;
                                quizzInfos.resultatFin = false;
                                break;
                            }
                            case 1:
                            {
                                quizzInfos.noResultat = false;
                                quizzInfos.resultatEnContinu = true;
                                quizzInfos.resultatFin = false;
                                break;
                            }
                            case 2:
                            {
                                quizzInfos.noResultat = false;
                                quizzInfos.resultatEnContinu = false;
                                quizzInfos.resultatFin = true;
                                break;
                            }
                            default:
                            {
                                quizzInfos.noResultat = true;
                                quizzInfos.resultatEnContinu = false;
                                quizzInfos.resultatFin = false;
                                break;
                            }

                        }
                    }

                }
                else
                {
                    //questions / reponses
                    if (ligne.Length > 1)
                    {
                        string type = ligne[0];
                        if (type == "?")
                        {
                            //c'est une question 
                            string quest = ligne[1];
                            int nbReponses = 4;
                            if (ligne.Length > 2)
                            {
                                bool res = int.TryParse(ligne[2], out nbReponses);
                            }
                            string typestr = "QCM";
                            string imagePath = "";
                            string soundPath = "";
                            if (ligne.Length > 3) typestr = ligne[3];
                            if (ligne.Length > 4) imagePath = ligne[4];
                            if (ligne.Length > 5) soundPath = ligne[5];



                            AddQuestion(quest, typestr, nbReponses, imagePath, soundPath);

                            numquestion++;


                        }
                        else
                        {
                            if (type == "0")
                            {
                                //mauvaise reponse
                                string rep0 = ligne[1];
                                AddMauvaiseReponse(rep0);
                            }
                            else
                            {
                                if (type == "1")
                                {
                                    //bonne reponse
                                    string rep1 = ligne[1];
                                    AddBonneReponse(rep1);
                                }

                            }
                        }

                    }
                }

            }

        }
    }

    void ExporterCSV()
    {
        string path = EditorUtility.SaveFilePanel("Save csv file", "", quizzInfos.nameQuizz+".csv", "csv");

      
        int cpt = 0;
        foreach (QuestionsInfos quest in quizzInfos.myquizz)
        {
            cpt += quest.bonnesReponses.Count;
            cpt += quest.mauvaisesReponses.Count;
            cpt += 2;
        }
        int size = 1+ cpt;
        
        string[] result = new string[size];
        string timerstr = quizzInfos.tempsReponse.ToString();
        string typeCorrection = "0";
        if (quizzInfos.resultatEnContinu) typeCorrection = "1";
        if (quizzInfos.resultatFin) typeCorrection = "2";
        result[0] = " ;"+quizzInfos.nameQuizz + ";" + timerstr + ";" + typeCorrection;

        int index = 1;
        foreach (QuestionsInfos quest in quizzInfos.myquizz)
        {
          
            result[index] = "?;" + quest.question + ";QCM;"+quest.pathImage+";"+quest.pathClip;
            index++;


            foreach (ReponseInfos rep in quest.bonnesReponses)
            {
                result[index] = "1;" + rep.reponse;
                index++;
            }
            foreach (ReponseInfos rep in quest.mauvaisesReponses)
            {
                result[index] = "0;" + rep.reponse;
                index++;
            }
            result[index] = "";
            index++;
        }


            if (path.Length != 0)
        {
            File.WriteAllLines(path, result);
        }
    }

    void AddQuestion(string str, string typeQuestion, int nbrep, string imagepath, string soundpath)
    {
       
        QuestionsInfos newItem = new QuestionsInfos();
        int num = quizzInfos.myquizz.Count + 1;
        newItem.name = "Question " + num;
        newItem.question = str;
        if(imagepath != "")
        {
            newItem.withImage = true;
            newItem.pathImage = imagepath;
            newItem.texture = (Sprite)AssetDatabase.LoadAssetAtPath("Assets/" + imagepath, typeof(Sprite));

            if (newItem.texture == null)
                Debug.Log(" Error : " + imagepath + " is not found");
         //   texture = newItem.texture;

        }

        if(soundpath !="")
        {
            newItem.clipReponse = (AudioClip)AssetDatabase.LoadAssetAtPath("Assets/" + soundpath, typeof(AudioClip));
            newItem.pathClip = soundpath;
            if(newItem.clipReponse == null)
            {
                Debug.Log(" Error : " + soundpath + " is not found");
            }
        }
      
        quizzInfos.myquizz.Add(newItem);
        viewIndex++;

    }

    void SupprimerQuestion()
    {
        quizzInfos.myquizz.RemoveAt(viewIndex - 1);
        viewIndex--;

    }

    void AddBonneReponse(string rep)
    {
        ReponseInfos newItem = new ReponseInfos();
        newItem.reponse = rep;
        quizzInfos.myquizz[viewIndex - 1].bonnesReponses.Add(newItem);
    }

    void AddMauvaiseReponse(string rep)
    {
        ReponseInfos newItem = new ReponseInfos();
        newItem.reponse = rep;
        quizzInfos.myquizz[viewIndex - 1].mauvaisesReponses.Add(newItem);
    }

    void SupprimerBonneReponse(int j)
    {
        quizzInfos.myquizz[viewIndex - 1].bonnesReponses.RemoveAt(j);
    }
    void SupprimerMauvaiseReponse(int j)
    {
        quizzInfos.myquizz[viewIndex - 1].mauvaisesReponses.RemoveAt(j);
    }

    void Generate()
    {
        errorText = "";
        // verifications
        Verification();

        // si  au moins une question
        if (quizzInfos.myquizz.Count == 0)
        {
            ShowError("Error: You must add a question.");
           
        }

        // si l'utilisateur n'a pas mis de prefab on prend celui par defaut
        if(quizzInfos.prefabWindow == null)
        {
            Debug.Log(" default prefab window ...");
            quizzInfos.prefabWindow = Resources.Load<GameObject>("ModelePrefab2/WindowQuestionPrefab");//WindowQuestionPrefab
        }
        if(quizzInfos.prefabResultat == null && quizzInfos.noResultat == false)
        {
            Debug.Log(" default prefab window resultat...");
            quizzInfos.prefabResultat = Resources.Load<GameObject>("ModelePrefab2/WindowResultatPrefab");
        }
        if(quizzInfos.prefabManagers == null)
        {
            quizzInfos.prefabManagers = Resources.Load<GameObject>("Managers");
        }
        if (quizzInfos.prefabAnswers == null)
        {
            quizzInfos.prefabAnswers = Resources.Load<GameObject>("ModelePrefab2/AnswerPrefab");
        }

        // si au moins une bonne reponse pour chaque question
        // si suffisamment de mauvaise reponse pour chaque question
        foreach (QuestionsInfos quest in quizzInfos.myquizz)
        {
            if (quest.mauvaisesReponses.Count < quest.reponsesVisibles - quest.bonnesReponses.Count)
            {
                ShowError("Error: there are not enough wrong answers.");

            }
            if (quest.bonnesReponses.Count == 0)
            {
                ShowError("Error: you need at least one good answer.");
                
            }       
        }

        quizzInfos.Init(true);
        managerWindows.quizzInfos = quizzInfos;

        EditorUtility.SetDirty(quizzInfos);
        if (errorText != "") return ;


        //verification si le GAO existe déjà
        string nomGao = "Quizz  " + quizzInfos.nameQuizz;
        GameObject gg = GameObject.Find("Canvas/" + nomGao);
        if (gg != null)
        {
           
            DestroyImmediate(gg);
        }

        // generation du quizz
        GameObject racine = canvasGao;
        GameObject gaoParent = new GameObject("MyGO", typeof(RectTransform));
        gaoParent.name = nomGao;
        gaoParent.transform.SetParent(racine.transform,false);

        RectTransform rec = gaoParent.GetComponent<RectTransform>();
        rec.anchorMin = new Vector2(0.0f, 0.0f);
        rec.anchorMax = new Vector2(1.0f, 1.0f);
        rec.offsetMin = new Vector2(0.0f, 0.0f);
        rec.offsetMax = new Vector2(0.0f, 0.0f);

      
        // la fenetre
        int num = 1;
        GameObject gao = Instantiate(quizzInfos.prefabWindow);
        gao.name = "Question " + num;
        gao.transform.SetParent(gaoParent.transform,false);
   

     
        PageQuestion page = gao.GetComponent<PageQuestion>();
        if (page) page.nextButton.onClick.AddListener(managerWindows.pageNext);
       
        if (page != null)
        {
            if (quizzInfos.limiteTemps)
            {
                page.timer.nbSeconds = quizzInfos.tempsReponse;
                page.timer.gameObject.SetActive(true);
            }
            else
            {
                page.timer.gameObject.SetActive(false);
            }
            page.InitQuestion(quizzInfos.myquizz[0].question);

            if(quizzInfos.myquizz[0].withImage)
            {
                page.InitImage(quizzInfos.myquizz[0].texture);
            }
        }

        int nbBonneReponse = quizzInfos.myquizz[0].bonnesReponses.Count;
        if (nbBonneReponse == 1)
            quizzInfos.myquizz[0].reponseUnique = true;
        else
            quizzInfos.myquizz[0].reponseUnique = false;

        for (int j = 0; j < nbBonneReponse; j++)
        {

            page.InitBonneReponse(quizzInfos.prefabAnswers, quizzInfos.myquizz[0].bonnesReponses[j].reponse);
        }
      
        int nbMauvaiseReponse = quizzInfos.myquizz[0].reponsesVisibles - nbBonneReponse;

        int size = quizzInfos.myquizz[0].mauvaisesReponses.Count;
        List<string> listeReponse = new List<string>(size);
        for (int index = 0; index < size; index++)
        {
            listeReponse.Add(quizzInfos.myquizz[0].mauvaisesReponses[index].reponse);
        }

        for (int j = 0; j < nbMauvaiseReponse; j++)
        {
            int rand = (int)(Random.value * listeReponse.Count);
            quizzInfos.ResetAnswers(0, listeReponse[rand]);
            page.InitMauvaiseReponse(quizzInfos.prefabAnswers, listeReponse[rand]);
            listeReponse.RemoveAt(rand);
        }

        page.Melanger(quizzInfos.myquizz[0].reponseUnique);
    }

    void ShowError(string error)
    {
        errorText = error;
    }
}