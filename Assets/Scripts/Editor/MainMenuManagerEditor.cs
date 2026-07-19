#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(MainMenuManager))]
public class MainMenuManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var menu = (MainMenuManager)target;
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Chapter setup helper", EditorStyles.boldLabel);

        if (GUILayout.Button("Find & wire Chapter Selection Panel"))
        {
            WireChapterPanel(menu);
        }
    }

    private static void WireChapterPanel(MainMenuManager menu)
    {
        var panel = GameObject.Find("ChapterSelectionPanel");
        if (panel == null)
        {
            EditorUtility.DisplayDialog(
                "Chapter Selection Panel",
                "No GameObject named \"ChapterSelectionPanel\" found in the open scene.\n\n" +
                "Create one under Canvas (UI → Panel), name it exactly ChapterSelectionPanel, then click this button again.",
                "OK");
            return;
        }

        var so = new SerializedObject(menu);
        var prop = so.FindProperty("chapterSelectionPanel");
        if (prop == null)
        {
            EditorUtility.DisplayDialog("Error", "chapterSelectionPanel field not found on MainMenuManager.", "OK");
            return;
        }

        prop.objectReferenceValue = panel;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(menu);

        if (!panel.activeSelf)
            Debug.Log("[MainMenuManager] ChapterSelectionPanel is inactive (correct for menu start).");

        Debug.Log("[MainMenuManager] Wired Chapter Selection Panel → " + panel.name, panel);
    }
}
#endif
