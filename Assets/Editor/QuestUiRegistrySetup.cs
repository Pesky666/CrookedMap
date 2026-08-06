using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class QuestUiRegistrySetup
{
    [MenuItem("Tools/Crooked Map/Connect Authored Quest UI")]
    public static void Configure()
    {
        var canvas = FindSceneObject("Canvas");
        var quests = FindSceneObject("QUESTS");
        var popup = FindSceneObject("QuestComplete Popup");
        if (canvas == null || quests == null || popup == null)
        {
            Debug.LogError("Quest UI setup needs Canvas, QUESTS, and QuestComplete Popup in the open scene.");
            return;
        }

        // The service lives on the authored Canvas so these are real Inspector scene
        // references, not links discovered by a runtime-created object.
        var manager = canvas.GetComponent<TaskListManager>();
        if (manager == null) manager = Undo.AddComponent<TaskListManager>(canvas);
        Undo.RecordObject(manager, "Connect Authored Quest UI");
        manager.ConfigureAuthoredUi(quests, popup);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(canvas.scene);
        Debug.Log("Quest UI and TaskListManager connected to Canvas. Save the scene.");
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (!transform.gameObject.scene.IsValid()) continue;
            if (transform.name.Trim().Equals(objectName, StringComparison.OrdinalIgnoreCase)) return transform.gameObject;
        }
        return null;
    }
}
