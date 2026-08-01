using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LocationSceneMarkupProof
{
    private const string ScenePath = "Assets/Scenes/Episode 1.unity";

    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ProveMarkup();
            Debug.Log(
                "LOCATION SCENE MARKUP PROOF PASSED: Pub, Village Square, Shop, and Woods links are populated.");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void ProveMarkup()
    {
        var locations = GameObject.Find("LOCATIONS");
        Require(locations != null, "LOCATIONS root was not found.");

        var pub = RequireChild(locations.transform, "PUB");
        var square = RequireChild(locations.transform, "VILLAGE_SQUARE");
        var shop = RequireChild(locations.transform, "SHOP");
        var woods = RequireChild(locations.transform, "WOODS");

        RequireVolume(pub, "LOCATION_PUB", "EP01_PUB");
        RequireEntrance(pub, "ENTRANCE_PUB_FROM_SQUARE", "EP01_PUB_FROM_SQUARE", "EP01_PUB");
        RequirePortal(pub, "EXIT_PUB_TO_SQUARE", "EP01_SQUARE_FROM_PUB");

        RequireVolume(square, "LOCATION_VILLAGE_SQUARE", "EP01_VILLAGE_SQUARE");
        RequireEntrance(
            square,
            "ENTRANCE_SQUARE_FROM_PUB",
            "EP01_SQUARE_FROM_PUB",
            "EP01_VILLAGE_SQUARE");
        RequireEntrance(
            square,
            "ENTRANCE_SQUARE_FROM_SHOP",
            "EP01_SQUARE_FROM_SHOP",
            "EP01_VILLAGE_SQUARE");
        RequireEntrance(
            square,
            "ENTRANCE_SQUARE_FROM_WOODS",
            "EP01_SQUARE_FROM_WOODS",
            "EP01_VILLAGE_SQUARE");
        RequirePortal(square, "EXIT_SQUARE_TO_PUB", "EP01_PUB_FROM_SQUARE");
        RequirePortal(square, "EXIT_SQUARE_TO_SHOP", "EP01_SHOP_FROM_SQUARE");
        RequirePortal(square, "EXIT_SQUARE_TO_WOODS", "EP01_WOODS_FROM_SQUARE");

        RequireVolume(shop, "LOCATION_SHOP", "EP01_SHOP");
        RequireEntrance(
            shop,
            "ENTRANCE_SHOP_FROM_SQUARE",
            "EP01_SHOP_FROM_SQUARE",
            "EP01_SHOP");
        RequirePortal(shop, "EXIT_SHOP_TO_SQUARE", "EP01_SQUARE_FROM_SHOP");

        RequireVolume(woods, "LOCATION_WOODS", "EP01_WOODS");
        RequireEntrance(
            woods,
            "ENTRANCE_WOODS_FROM_SQUARE",
            "EP01_WOODS_FROM_SQUARE",
            "EP01_WOODS");
        RequirePortal(woods, "EXIT_WOODS_TO_SQUARE", "EP01_SQUARE_FROM_WOODS");
    }

    private static void RequireVolume(Transform room, string objectName, string locationId)
    {
        var marker = RequireChild(room, objectName);
        var volume = marker.GetComponent<PlayerLocationVolume>();
        var collider = marker.GetComponent<BoxCollider2D>();
        Require(volume != null, $"{objectName} has no PlayerLocationVolume.");
        Require(collider != null, $"{objectName} has no BoxCollider2D.");
        Require(!collider.enabled, $"{objectName} must remain disabled until positioned.");
        var serialized = new SerializedObject(volume);
        Require(serialized.FindProperty("locationId").stringValue == locationId,
            $"{objectName} has the wrong location ID.");
    }

    private static void RequireEntrance(
        Transform room,
        string objectName,
        string entranceId,
        string locationId)
    {
        var entrance = RequireChild(room, objectName).GetComponent<LocationEntrance>();
        Require(entrance != null, $"{objectName} has no LocationEntrance.");
        Require(entrance.EntranceId == entranceId, $"{objectName} has the wrong entrance ID.");
        Require(entrance.LocationId == locationId, $"{objectName} has the wrong location ID.");
    }

    private static void RequirePortal(Transform room, string objectName, string destinationId)
    {
        var marker = RequireChild(room, objectName);
        var portal = marker.GetComponent<LocationPortal>();
        var collider = marker.GetComponent<BoxCollider2D>();
        Require(portal != null, $"{objectName} has no LocationPortal.");
        Require(collider != null, $"{objectName} has no BoxCollider2D.");
        Require(!collider.enabled, $"{objectName} must remain disabled until positioned.");
        Require(portal.DestinationEntranceId == destinationId,
            $"{objectName} has the wrong destination entrance ID.");
    }

    private static Transform RequireChild(Transform parent, string objectName)
    {
        foreach (Transform child in parent)
            if (child.name.Equals(objectName, StringComparison.OrdinalIgnoreCase)) return child;
        throw new InvalidOperationException($"{parent.name}/{objectName} was not found.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
