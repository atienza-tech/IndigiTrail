#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MemoryCardManager))]
public class MemoryCardManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(12f);
        EditorGUILayout.LabelField("Memory Game Tester", EditorStyles.boldLabel);

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox(
                "Enter Play Mode to test the memory game without changing the current quest.",
                MessageType.Info);
        }

        MemoryCardManager manager = (MemoryCardManager)target;

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            GUIStyle testerButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fixedHeight = 34f,
                fontStyle = FontStyle.Bold
            };

            if (!manager.IsTesterMode)
            {
                if (GUILayout.Button("Start Memory Game Tester", testerButtonStyle))
                    manager.StartTesterActivity();
            }
            else
            {
                if (GUILayout.Button("Stop Memory Game Tester", testerButtonStyle))
                    manager.StopTesterActivity();
            }
        }

        EditorGUILayout.HelpBox(
            "Tester mode does not save pairs or complete Week 2 progress.",
            MessageType.None);
    }
}
#endif
