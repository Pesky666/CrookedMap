#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class IrisWarpTriggerSceneSetup
{
    [MenuItem("Tools/Crooked Map/Connect Authored Warp Trees")]
    private static void ConnectWarpTrees()
    {
        var connected = 0;
        foreach (var tree in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!tree.name.Equals("WarpTree", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (tree.GetComponent<Collider2D>() == null) continue;
            if (tree.GetComponent<IrisWarpTrigger>() == null) Undo.AddComponent<IrisWarpTrigger>(tree.gameObject);
            connected++;
        }
        if (connected > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"Connected {connected} authored WarpTree trigger(s).");
    }
}
#endif
