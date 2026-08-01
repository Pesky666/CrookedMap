using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TitleFlowProof
{
    private const string ScenePath = "Assets/Scenes/Episode 1.unity";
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
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
            ProveTitleFlow();
            Debug.Log("TITLE FLOW PROOF PASSED: authored players persisted and all three title buttons configured the expected player set.");
            exitCode = 0;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            exitCode = 1;
        }
        EditorApplication.ExitPlaymode();
    }

    private static void ProveTitleFlow()
    {
        var players = UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include);
        var bronch = players.FirstOrDefault(player => player.name.Equals("BRONCH", StringComparison.OrdinalIgnoreCase));
        var pip = players.FirstOrDefault(player => player.name.Equals("PIP", StringComparison.OrdinalIgnoreCase));
        Require(bronch != null, "The authored BRONCH Player was not present.");
        Require(pip != null, "The authored PIP Player was not present.");
        Require(bronch.gameObject.activeSelf && pip.gameObject.activeSelf,
            "A Player root was deactivated or removed during title setup.");
        Require(bronch.gameObject.scene.path == ScenePath,
            "BRONCH was moved out of the authored Episode 1 scene.");
        Require(pip.gameObject.scene.path == ScenePath,
            "PIP was moved out of the authored Episode 1 scene.");
        RequireDialogueHidden();
        RequirePresentButUncontrolled(bronch);
        RequirePresentButUncontrolled(pip);
        RequireLocationOutlines();
        RequireExitOutlines();

        FindButton("1 player Bronch").onClick.Invoke();
        RequirePlaying(bronch);
        Require(Mathf.Abs(bronch.LocationBannerDuration - 2.5f) < 0.001f,
            "The production location banner duration is not 2.5 seconds.");
        Require(bronch.IsLocationBannerVisible && !string.IsNullOrWhiteSpace(bronch.LocationBannerText),
            "The selected Player did not receive a five-second location arrival banner.");
        RequirePresentButUncontrolled(pip);

        bronch.PrepareForTitleScreen();
        pip.PrepareForTitleScreen();
        FindButton("1 player Pip").onClick.Invoke();
        RequirePresentButUncontrolled(bronch);
        RequirePlaying(pip);

        bronch.PrepareForTitleScreen();
        pip.PrepareForTitleScreen();
        FindButton("2 player").onClick.Invoke();
        RequirePlaying(bronch);
        RequirePlaying(pip);
        Require(bronch.PlayerSlot == 1 && pip.PlayerSlot == 2,
            "Two-player mode did not assign the expected player slots.");
        RequirePlayersDoNotPush(bronch, pip);
        RequireRoomLimitsAndUnscaledCamera(bronch);

        ProveIndependentInventories(bronch, pip);
        RequireLocationBannersExpire();
    }

    private static void RequireDialogueHidden()
    {
        var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        var dialogue = transforms.FirstOrDefault(candidate =>
            candidate.name.Equals("Dialogue", StringComparison.OrdinalIgnoreCase));
        Require(dialogue != null, "The authored Dialogue panel was not present.");
        Require(!dialogue.gameObject.activeSelf, "The Dialogue panel started visible.");
    }

    private static void RequireLocationBannersExpire()
    {
        var expiryMethod = typeof(PlayerController).GetMethod(
            "UpdateLocationBannerExpiry",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Require(expiryMethod != null, "The location banner expiry method was not found.");
        foreach (var player in PlayerController.Instances)
        {
            if (player == null || !player.IsPlaying) continue;
            expiryMethod.Invoke(player, new object[] { float.MaxValue });
            Require(!player.IsLocationBannerVisible,
                $"{player.name} location banner remained visible after five seconds.");
            Require(string.IsNullOrWhiteSpace(player.LocationBannerText),
                $"{player.name} retained stale location banner text after five seconds.");
        }
        RequireDialogueHidden();
    }

    private static void RequireRoomLimitsAndUnscaledCamera(PlayerController player)
    {
        Require(PlayerLocationVolume.TryGet(player.CurrentLocationId, out var location),
            $"{player.name} was not assigned an authored location.");
        var playerCollider = player.GetComponent<Collider2D>();
        var padding = playerCollider != null ? (Vector2)playerCollider.bounds.extents : Vector2.zero;
        var bounds = location.WorldBounds;
        var outside = (Vector2)bounds.max + Vector2.one * 10f;
        var constrained = location.ClampWorldPosition(outside, padding);
        Require(constrained.x <= bounds.max.x - padding.x + 0.001f &&
                constrained.y <= bounds.max.y - padding.y + 0.001f,
            "The Player can move beyond the rendered location boundary.");

        MultiplayerCameraController.ConfigureActivePlayers();
        var camera = Camera.main;
        Require(camera != null, "The main camera was not present.");
        var cameraPosition = camera.transform.position;
        var cameraSize = camera.orthographicSize;
        var body = player.GetComponent<Rigidbody2D>();
        var originalPosition = body != null ? body.position : (Vector2)player.transform.position;
        if (body != null) body.position = constrained;
        player.transform.position = constrained;
        MultiplayerCameraController.ConfigureActivePlayers();
        Require(Vector3.Distance(camera.transform.position, cameraPosition) > 0.0001f,
            "The camera did not follow the Player.");
        Require(Mathf.Abs(camera.orthographicSize - cameraSize) < 0.001f,
            "Two-player camera following changed the camera scale.");
        if (body != null) body.position = originalPosition;
        player.transform.position = originalPosition;
    }

    private static void RequireLocationOutlines()
    {
        var locations = UnityEngine.Object.FindObjectsByType<PlayerLocationVolume>(FindObjectsInactive.Include);
        Require(locations.Length >= 4, "The four authored location volumes were not present.");
        foreach (var location in locations)
        {
            var outline = location.GetComponent<LineRenderer>();
            Require(outline != null && outline.enabled,
                $"{location.name} did not create its in-game LineRenderer outline.");
            Require(outline.loop && outline.positionCount >= 3,
                $"{location.name} created an invalid location outline.");
        }
    }

    private static void RequireExitOutlines()
    {
        var exits = UnityEngine.Object.FindObjectsByType<LocationPortal>(FindObjectsInactive.Include);
        Require(exits.Length >= 6, "The authored location exits were not present.");
        foreach (var exit in exits)
        {
            var outline = exit.GetComponent<LineRenderer>();
            Require(outline != null && outline.enabled,
                $"{exit.name} did not create its in-game red LineRenderer outline.");
            Require(outline.loop && outline.positionCount == 4,
                $"{exit.name} created an invalid exit outline.");
            Require(outline.startColor.r > 0.9f && outline.startColor.g < 0.1f,
                $"{exit.name} did not create a red exit outline.");
        }
    }

    private static void RequirePlayersDoNotPush(PlayerController first, PlayerController second)
    {
        var firstColliders = first.GetComponentsInChildren<Collider2D>(true);
        var secondColliders = second.GetComponentsInChildren<Collider2D>(true);
        Require(firstColliders.Length > 0 && secondColliders.Length > 0,
            "A Player collider was missing.");
        foreach (var firstCollider in firstColliders)
        foreach (var secondCollider in secondColliders)
            Require(Physics2D.GetIgnoreCollision(firstCollider, secondCollider),
                "The two Players can still physically push each other.");
    }

    private static void ProveIndependentInventories(PlayerController bronch, PlayerController pip)
    {
        var bronchInventory = bronch.Inventory;
        var pipInventory = pip.Inventory;
        Require(bronchInventory != null && pipInventory != null,
            "A two-player inventory component was missing.");
        Require(bronchInventory.TryOpenInventory(), "Player 1 inventory did not open.");
        Require(bronch.IsInputLocked, "Player 1 remained controllable behind their inventory.");
        Require(pip.CanAcceptInput, "Player 1 inventory blocked Player 2 controls.");

        Require(pipInventory.TryOpenInventory(), "Player 2 inventory did not open independently.");
        Require(bronchInventory.IsOpen && pipInventory.IsOpen,
            "Opening Player 2 inventory closed Player 1 inventory.");
        var left = MultiplayerCameraController.GetPlayerViewport(1);
        var right = MultiplayerCameraController.GetPlayerViewport(2);
        Require(left.xMax <= right.xMin && left.width <= 0.5f && right.width <= 0.5f,
            "Two-player inventory viewports overlap or cover the full screen.");

        bronchInventory.CloseInventory();
        pipInventory.CloseInventory();
        Require(bronch.CanAcceptInput && pip.CanAcceptInput,
            "Closing inventories did not restore both Player controls.");
    }

    private static Button FindButton(string objectName)
    {
        var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
        var button = buttons.FirstOrDefault(candidate =>
            candidate.name.Equals(objectName, StringComparison.OrdinalIgnoreCase));
        Require(button != null, $"Authored Button '{objectName}' was not found.");
        return button;
    }

    private static void RequirePresentButUncontrolled(PlayerController player)
    {
        Require(player.gameObject.activeSelf, $"{player.name} root is inactive.");
        Require(player.gameObject.scene.path == ScenePath, $"{player.name} left the Episode 1 scene.");
        Require(!player.IsPlaying, $"{player.name} unexpectedly accepted Player input.");
        Require(!player.IsInputLocked, $"{player.name} was locked by dialogue before title selection.");
        Require(player.GetComponent<SpriteRenderer>().enabled, $"{player.name} was hidden.");
        Require(player.GetComponent<Collider2D>().enabled, $"{player.name} collider was disabled.");
        Require(player.GetComponent<Rigidbody2D>().simulated, $"{player.name} physics was disabled.");
        Require(!player.GetComponent<InventoryManager>().enabled, $"{player.name} inventory accepted input.");
    }

    private static void RequirePlaying(PlayerController player)
    {
        Require(player.gameObject.activeSelf, $"{player.name} root was removed/deactivated.");
        Require(player.gameObject.scene.path == ScenePath, $"{player.name} left the Episode 1 scene.");
        Require(player.IsPlaying, $"{player.name} was not configured for play.");
        Require(player.CanAcceptInput, $"{player.name} remained input-suppressed after selection.");
        Require(player.GetComponent<SpriteRenderer>().enabled, $"{player.name} renderer was not enabled.");
        Require(player.GetComponent<Collider2D>().enabled, $"{player.name} collider was not enabled.");
        Require(player.GetComponent<Rigidbody2D>().simulated, $"{player.name} physics was not enabled.");
        Require(player.GetComponent<InventoryManager>().enabled, $"{player.name} inventory was not enabled.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
