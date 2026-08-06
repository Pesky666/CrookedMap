using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class QuestUiSceneSetup
{
    [MenuItem("Tools/Crooked Map/Remove Legacy TaskList UI")]
    public static void RemoveLegacyTaskListUi()
    {
        var roots = new List<GameObject>();
        foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!transform.name.Trim().Equals("TaskList", StringComparison.OrdinalIgnoreCase)) continue;
            var ancestor = transform.parent;
            var nestedInLegacyRoot = false;
            while (ancestor != null)
            {
                if (ancestor.name.Trim().Equals("TaskList", StringComparison.OrdinalIgnoreCase))
                {
                    nestedInLegacyRoot = true;
                    break;
                }
                ancestor = ancestor.parent;
            }
            if (!nestedInLegacyRoot) roots.Add(transform.gameObject);
        }

        foreach (var root in roots) Undo.DestroyObjectImmediate(root);
        if (roots.Count > 0) EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"Removed {roots.Count} legacy TaskList UI root(s). Save the scene when ready.");
    }
}
