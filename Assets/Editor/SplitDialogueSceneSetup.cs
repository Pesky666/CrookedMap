#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SplitDialogueSceneSetup
{
    [MenuItem("Tools/Crooked Map/Connect Authored Split Dialogue")]
    private static void Connect()
    {
        var connected = 0;
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            var authoredName = transform.name.Trim();
            var slot = authoredName.Equals("Dialogue_P1", System.StringComparison.OrdinalIgnoreCase) ? 1 :
                authoredName.Equals("Dialogue_P2", System.StringComparison.OrdinalIgnoreCase) ? 2 : 0;
            if (slot == 0) continue;
            if (transform.GetComponent<Canvas>() == null) Undo.AddComponent<Canvas>(transform.gameObject);
            if (transform.GetComponent<CanvasScaler>() == null) Undo.AddComponent<CanvasScaler>(transform.gameObject);
            if (transform.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(transform.gameObject);
            var presentation = transform.GetComponent<SplitDialoguePresentation>();
            if (presentation == null) presentation = Undo.AddComponent<SplitDialoguePresentation>(transform.gameObject);
            presentation.ConfigurePlayerSlot(slot);
            transform.gameObject.SetActive(false);
            connected++;
        }
        if (connected > 0) EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"Connected {connected} authored split dialogue panel(s).");
    }
}
#endif
