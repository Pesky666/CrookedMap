using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LocationTransitionProof
{
    private static int frames;
    private static int exitCode;
    private static bool previousEnterPlayModeOptionsEnabled;
    private static EnterPlayModeOptions previousEnterPlayModeOptions;

    public static void Run()
    {
        previousEnterPlayModeOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        previousEnterPlayModeOptions = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            frames = 0;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorSettings.enterPlayModeOptionsEnabled = previousEnterPlayModeOptionsEnabled;
            EditorSettings.enterPlayModeOptions = previousEnterPlayModeOptions;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.Exit(exitCode);
        }
    }

    private static void Tick()
    {
        if (++frames < 10) return;
        EditorApplication.update -= Tick;
        try
        {
            ProveFourRoomLoop();
            Debug.Log(
                "LOCATION TRANSITION PROOF PASSED: Village Square independently links to Shop and Woods.");
            exitCode = 0;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            exitCode = 1;
        }
        EditorApplication.ExitPlaymode();
    }

    private static void ProveFourRoomLoop()
    {
        var pub = CreateRoom("Pub", "EP01_PUB", "EP01_PUB_FROM_WOODS", new Vector2(0, 0));
        var square = CreateRoom(
            "Village Square",
            "EP01_VILLAGE_SQUARE",
            "EP01_SQUARE_FROM_PUB",
            new Vector2(10, 0));
        var shop = CreateRoom("Shop", "EP01_SHOP", "EP01_SHOP_FROM_SQUARE", new Vector2(20, 0));
        var woods = CreateRoom("Woods", "EP01_WOODS", "EP01_WOODS_FROM_SHOP", new Vector2(30, 0));

        var pubToSquare = CreatePortal(pub, "Pub to Square", square.EntranceId);
        var squareToShop = CreatePortal(square, "Square to Shop", shop.EntranceId);
        var shopToSquare = CreatePortal(shop, "Shop to Square", square.EntranceId);
        var squareToWoods = CreatePortal(square, "Square to Woods", woods.EntranceId);
        var woodsToPub = CreatePortal(woods, "Woods to Pub", pub.EntranceId);

        Require(squareToShop.transform.parent == square.transform &&
                squareToWoods.transform.parent == square.transform,
            "The two branching portals are not owned by Village Square.");
        Require(squareToShop.DestinationEntranceId != squareToWoods.DestinationEntranceId,
            "Village Square's two portals do not target distinct locations.");

        var playerObject = new GameObject("TEST PLAYER");
        var player = playerObject.AddComponent<PlayerController>();
        player.ConfigurePlayer(1, PlayerCharacter.Bronch);

        ProveTravel(pubToSquare, player, square);
        ProveTravel(squareToShop, player, shop);
        ProveTravel(shopToSquare, player, square);
        ProveTravel(squareToWoods, player, woods);
        ProveTravel(woodsToPub, player, pub);

        var beforeMissingLink = PlayerPosition(player);
        var missingLink = CreatePortal(pub, "Broken Link", "EP01_DOES_NOT_EXIST");
        Require(!missingLink.TryTravel(player), "A portal travelled to a missing entrance.");
        Require(Vector2.Distance(beforeMissingLink, PlayerPosition(player)) < 0.001f,
            "A failed transition moved the Player.");
    }

    private static LocationEntrance CreateRoom(
        string roomName,
        string locationId,
        string entranceId,
        Vector2 position)
    {
        var room = new GameObject(roomName);
        room.transform.position = position;
        var entrance = room.AddComponent<LocationEntrance>();
        entrance.Configure(entranceId, locationId);
        return entrance;
    }

    private static LocationPortal CreatePortal(
        LocationEntrance room,
        string portalName,
        string destinationEntranceId)
    {
        var portalObject = new GameObject(portalName);
        portalObject.transform.SetParent(room.transform, false);
        portalObject.AddComponent<BoxCollider2D>();
        var portal = portalObject.AddComponent<LocationPortal>();
        portal.Configure(destinationEntranceId, 0f);
        return portal;
    }

    private static void ProveTravel(
        LocationPortal portal,
        PlayerController player,
        LocationEntrance destination)
    {
        Require(portal.TryTravel(player),
            $"Portal did not reach '{destination.EntranceId}'.");
        Require(player.CurrentLocationId == destination.LocationId,
            $"Player location was not updated to '{destination.LocationId}'.");
        Require(Vector2.Distance(PlayerPosition(player), destination.ArrivalPosition) < 0.001f,
            $"Player did not arrive at '{destination.EntranceId}'.");
    }

    private static Vector2 PlayerPosition(PlayerController player)
    {
        var body = player.GetComponent<Rigidbody2D>();
        return body != null ? body.position : (Vector2)player.transform.position;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
