using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VetchRatKingQuestSetup
{
    private const string ScenePath = "Assets/Scenes/Episode 1.unity";

    [MenuItem("Tools/Crooked Map/Configure Vetch Rat King Quest")]
    public static void Configure()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var vetch = FindSceneObject("VETCH");
        var crown = FindSceneObject("RAT_CROWN");
        if (vetch == null || crown == null)
        {
            Debug.LogError("VETCH and RAT_CROWN must both exist in Episode 1.");
            return;
        }

        var offer = vetch.GetComponent<QuestOfferDialogue>();
        if (offer == null) offer = vetch.AddComponent<QuestOfferDialogue>();
        Set(offer, "offersQuest", true);
        Set(offer, "prompt", "NEED A QUEST?");
        Set(offer, "yesLabel", "YES");
        Set(offer, "noLabel", "NO");
        Set(offer, "acceptedDialogue", "KILL THE RAT KING. BRING ME HIS CROWN.");
        Set(offer, "reminderDialogue", "BRING ME THE RAT KING'S CROWN.");
        Set(offer, "completedDialogue", "THE CROWN! DISGUSTING. PERFECT.");
        Set(offer, "taskId", "RAT_KING");
        Set(offer, "taskTitle", "KILL THE RAT KING");
        Set(offer, "taskTarget", 1);
        Set(offer, "requiredItemId", "RAT_KING_CROWN");
        Set(offer, "consumeRequiredItem", true);

        var oldDialogue = vetch.GetComponent<NPCDialogue>();
        if (oldDialogue != null) Set(oldDialogue, "unlocksTask", false);

        var pickup = crown.GetComponent<QuestItemPickup>();
        if (pickup == null) pickup = crown.AddComponent<QuestItemPickup>();
        Set(pickup, "itemId", "RAT_KING_CROWN");
        Set(pickup, "itemName", "RAT KING CROWN");
        Set(pickup, "itemDescription", "THE RAT KING'S CROWN.");
        Set(pickup, "completesTaskId", string.Empty);
        crown.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Configured Vetch's Rat King quest. Add DropOnDeath to the authored Rat King and assign RAT_CROWN.");
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (transform.name.Equals(objectName, System.StringComparison.OrdinalIgnoreCase)) return transform.gameObject;
        return null;
    }

    private static void Set(Object target, string propertyName, object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(propertyName);
        if (property == null) return;
        switch (value)
        {
            case bool boolean: property.boolValue = boolean; break;
            case int integer: property.intValue = integer; break;
            case string text: property.stringValue = text; break;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
