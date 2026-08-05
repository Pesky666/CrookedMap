using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Episode 1.unity";

    [MenuItem("Crooked Map/Episode 1/Build Dungeon Route")]
    public static void BuildDungeonRoute()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var locations = FindSceneTransform("LOCATIONS");
        if (locations == null) throw new InvalidOperationException("LOCATIONS root was not found.");

        var woods = FindDirectChild(locations, "WOODS");
        var pond = FindDirectChild(locations, "POND");
        if (woods == null || pond == null)
            throw new InvalidOperationException("WOODS and POND must exist beneath LOCATIONS.");

        var grass = woods.GetComponentsInChildren<CuttableGrass>(true).FirstOrDefault();
        if (grass == null)
            throw new InvalidOperationException("No CuttableGrass component was found beneath WOODS.");

        var dungeon = GetOrCreateChild(locations, "DUNGEON");
        dungeon.localPosition = new Vector3(27.7f, 11.8f, 0f);

        var volumeObject = GetOrCreateChild(dungeon, "LOCATION_DUNGEON").gameObject;
        volumeObject.transform.localPosition = Vector3.zero;
        var volumeCollider = GetOrAdd<BoxCollider2D>(volumeObject);
        volumeCollider.size = new Vector2(12f, 9f);
        volumeCollider.isTrigger = true;
        var volume = GetOrAdd<PlayerLocationVolume>(volumeObject);
        SetString(volume, "locationId", "EP01_DUNGEON");
        SetString(volume, "displayName", "Dungeon");

        var dungeonArrivalObject = GetOrCreateChild(dungeon, "ENTRANCE_DUNGEON_FROM_WOODS").gameObject;
        dungeonArrivalObject.transform.localPosition = new Vector3(-4.5f, 0f, 0f);
        GetOrAdd<LocationEntrance>(dungeonArrivalObject)
            .Configure("EP01_DUNGEON_FROM_WOODS", "EP01_DUNGEON", Vector2.right * 0.8f);

        var pondArrivalObject = GetOrCreateChild(pond, "ENTRANCE_POND_FROM_DUNGEON").gameObject;
        pondArrivalObject.transform.localPosition = new Vector3(-7.5f, 6.2f, 0f);
        GetOrAdd<LocationEntrance>(pondArrivalObject)
            .Configure("EP01_POND_FROM_DUNGEON", "EP01_POND", Vector2.right * 0.8f);

        var dungeonExitObject = GetOrCreateChild(dungeon, "EXIT_DUNGEON_TO_POND").gameObject;
        dungeonExitObject.transform.localPosition = new Vector3(4.8f, 0f, 0f);
        var dungeonExitCollider = GetOrAdd<BoxCollider2D>(dungeonExitObject);
        dungeonExitCollider.size = new Vector2(0.8f, 1.5f);
        dungeonExitCollider.isTrigger = true;
        GetOrAdd<LocationPortal>(dungeonExitObject).Configure("EP01_POND_FROM_DUNGEON");

        var woodsPortalObject = GetOrCreateChild(woods, "ENTRANCE_WOODS_TO_DUNGEON").gameObject;
        woodsPortalObject.transform.position = grass.transform.position;
        var woodsPortalCollider = GetOrAdd<BoxCollider2D>(woodsPortalObject);
        woodsPortalCollider.size = new Vector2(0.8f, 0.8f);
        woodsPortalCollider.isTrigger = true;
        GetOrAdd<LocationPortal>(woodsPortalObject).Configure("EP01_DUNGEON_FROM_WOODS");

        var grassSettings = new SerializedObject(grass);
        grassSettings.FindProperty("revealObjectAfterPlayerLeaves").boolValue = true;
        grassSettings.FindProperty("objectToReveal").objectReferenceValue = woodsPortalObject;
        grassSettings.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("DUNGEON ROUTE BUILT: Woods grass -> Dungeon -> Pond.");
    }

    private static Transform FindDirectChild(Transform parent, string objectName)
    {
        foreach (Transform child in parent)
            if (child.name.Equals(objectName, StringComparison.OrdinalIgnoreCase)) return child;
        return null;
    }

    private static Transform FindSceneTransform(string objectName)
    {
        return UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .FirstOrDefault(candidate =>
                candidate.name.IndexOf(objectName, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static Transform GetOrCreateChild(Transform parent, string objectName)
    {
        var child = FindDirectChild(parent, objectName);
        if (child != null) return child;
        var created = new GameObject(objectName).transform;
        created.SetParent(parent, false);
        return created;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        var existing = target.GetComponent<T>();
        return existing != null ? existing : target.AddComponent<T>();
    }

    private static void SetString(UnityEngine.Object target, string propertyName, string value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
