using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EpisodeEndingSceneSetup
{
    [MenuItem("Tools/Crooked Map/Configure Episode 1 Rat Bride Ending")]
    public static void Configure()
    {
        var root = FindSceneObject("EP01_RAT_BRIDE_ENDING");
        if (root == null)
        {
            Debug.LogError("Create EP01_RAT_BRIDE_ENDING in the open scene first.");
            return;
        }

        var ending = root.GetComponent<EpisodeEndSequence>();
        if (ending == null) ending = Undo.AddComponent<EpisodeEndSequence>(root);
        SetReference(ending, "lastRat", FindSceneObject("LAST_RAT"));
        SetReference(ending, "lastRatStart", FindSceneObject("LAST_RAT_START")?.transform);
        SetReference(ending, "lastRatEnd", FindSceneObject("LAST_RAT_END")?.transform);
        SetReference(ending, "dialoguePanel", FindSceneObject("Dialogue"));
        var iris = FindSceneObject("IRIS");
        var irisOverlay = iris != null ? iris.GetComponent<IrisClosureOverlay>() : null;
        if (iris != null && irisOverlay == null) irisOverlay = Undo.AddComponent<IrisClosureOverlay>(iris);
        if (iris != null)
        {
            if (iris.GetComponent<CanvasRenderer>() == null) Undo.AddComponent<CanvasRenderer>(iris);
            var rect = iris.GetComponent<RectTransform>();
            Undo.RecordObject(rect, "Configure iris overlay");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            irisOverlay.color = Color.black;
            irisOverlay.raycastTarget = false;
            var title = FindSceneObject("EPISODE_TITLE");
            if (title != null) iris.transform.SetSiblingIndex(Mathf.Max(0, title.transform.GetSiblingIndex() - 1));
        }
        SetReference(ending, "irisOverlay", irisOverlay);
        SetReference(ending, "episodeTitle", FindSceneObject("EPISODE_TITLE"));
        var restart = FindChildRecursive(FindSceneObject("EPISODE_TITLE")?.transform, "RestartButton");
        SetReference(ending, "restartButton", restart != null ? restart.GetComponent<UnityEngine.UI.Button>() : null);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Rat Bride ending configured on EP01_RAT_BRIDE_ENDING. Save the scene when ready.");
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (transform.name.Trim().Equals(objectName, System.StringComparison.OrdinalIgnoreCase))
                return transform.gameObject;
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null) return null;
        if (parent.name.Trim().Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var found = FindChildRecursive(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    private static void SetReference(Object target, string propertyName, Object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(propertyName);
        if (property == null) return;
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
