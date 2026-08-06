using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RemoveMissingScriptsFromScene
{
    [MenuItem("Tools/Crooked Map/Remove Missing Scripts From Open Scene")]
    public static void RemoveMissingScripts()
    {
        var removed = 0;
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            removed += RemoveFromHierarchy(root);

        if (removed > 0) EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Removed {removed} missing script component(s) from '{scene.name}'. Save the scene.");
    }

    private static int RemoveFromHierarchy(GameObject gameObject)
    {
        var removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(gameObject);
        foreach (Transform child in gameObject.transform)
            removed += RemoveFromHierarchy(child.gameObject);
        return removed;
    }
}
