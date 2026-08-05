using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>One-click scene authoring for the Episode 1 lottery proof.</summary>
public static class LotteryRatRingSetup
{
    [MenuItem("Tools/Crooked Map/Configure Dave Lottery and Rat Rings")]
    public static void Configure()
    {
        var dave = Find("DAVE");
        if (dave == null)
        {
            Debug.LogError("Could not find authored DAVE in the open scene.");
            return;
        }
        var seller = dave.GetComponent<ItemPurchaseRedeemDialogue>();
        if (seller == null) seller = dave.AddComponent<ItemPurchaseRedeemDialogue>();
        Set(seller, "price", 1);
        Set(seller, "purchasedItemId", "LOTTERY_TICKET");
        Set(seller, "purchasedItemName", "LOTTERY TICKET");
        Set(seller, "purchasePrompt", "ONE GROAT FOR A TICKET?");
        Set(seller, "purchaseSuccess", "GOOD LUCK. BRING IT BACK TO SEE IF YOU WON.");
        Set(seller, "insufficientGold", "ONE GROAT PER TICKET.");
        Set(seller, "buyLabel", "BUY");
        Set(seller, "declineLabel", "NO");
        Set(seller, "rewardItemId", "RAT_RING");
        Set(seller, "rewardItemName", "RAT RING");
        Set(seller, "rewardDescription", "THE RATS SEEM TO LIKE IT.");
        Set(seller, "alreadyRewardedDialogue", "YOU ALREADY HAVE A RAT RING.");

        var count = 0;
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!transform.name.StartsWith("Rat", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (transform.GetComponent<EnemyBehaviour>() == null) continue;
            if (transform.GetComponent<ItemAttractionBehaviour>() == null)
                transform.gameObject.AddComponent<ItemAttractionBehaviour>();
            count++;
        }
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"Configured Dave's lottery and Rat Ring attraction on {count} rats. Save the scene.");
    }

    private static GameObject Find(string objectName)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (transform.name.Equals(objectName, System.StringComparison.OrdinalIgnoreCase)) return transform.gameObject;
        return null;
    }

    private static void Set(Object target, string field, object value)
    {
        var property = new SerializedObject(target).FindProperty(field);
        if (property == null) return;
        switch (value)
        {
            case int integer: property.intValue = integer; break;
            case float number: property.floatValue = number; break;
            case string text: property.stringValue = text; break;
        }
        property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }
}
