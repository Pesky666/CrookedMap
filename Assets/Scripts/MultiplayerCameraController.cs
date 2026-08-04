using System;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class MultiplayerCameraController : MonoBehaviour
{
    private static MultiplayerCameraController active;

    private Camera primary;
    private Camera secondary;
    private PlayerController[] players = Array.Empty<PlayerController>();
    private float gameplayOrthographicSize;
    private bool splitView;

    public static void ConfigureActivePlayers()
    {
        var camera = Camera.main;
        if (camera == null) return;
        var controller = camera.GetComponent<MultiplayerCameraController>();
        if (controller == null) controller = camera.gameObject.AddComponent<MultiplayerCameraController>();
        controller.RefreshPlayers();
        controller.UpdateView();
    }

    private void Awake()
    {
        active = this;
        primary = GetComponent<Camera>();
        gameplayOrthographicSize = primary.orthographicSize;
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }

    private void LateUpdate()
    {
        if (players.Length != GameSessionManager.PlayerCount) RefreshPlayers();
        UpdateView();
    }

    private void UpdateView()
    {
        if (players.Length == 0) return;
        if (players.Length == 1)
        {
            SetSharedView();
            Follow(primary, players[0].transform.position);
            return;
        }

        var sameLocation = string.Equals(
            players[0].CurrentLocationId,
            players[1].CurrentLocationId,
            StringComparison.OrdinalIgnoreCase);
        var inventoryNeedsPrivateView = players.Any(player =>
            player.Inventory != null && player.Inventory.IsOpen);
        if (sameLocation && !inventoryNeedsPrivateView)
        {
            SetSharedView();
            var midpoint = (players[0].transform.position + players[1].transform.position) * 0.5f;
            Follow(primary, midpoint);
        }
        else
        {
            SetSplitView();
            Follow(primary, players[0].transform.position);
            Follow(secondary, players[1].transform.position);
        }
    }

    public static Rect GetPlayerViewport(int playerSlot)
    {
        if (GameSessionManager.PlayerCount < 2) return new Rect(0, 0, 1, 1);
        var inventoryIsOpen = PlayerController.Instances.Any(player =>
            player != null && player.IsPlaying && player.Inventory != null && player.Inventory.IsOpen);
        if (inventoryIsOpen)
        {
            return playerSlot == 1
                ? new Rect(0, 0, 0.5f, 1)
                : new Rect(0.5f, 0, 0.5f, 1);
        }
        if (active != null)
        {
            if (active.primary != null &&
                (active.secondary == null || !active.secondary.enabled) &&
                active.primary.rect.width >= 0.99f)
                return active.primary.rect;
            if (playerSlot == 1 && active.primary != null) return active.primary.rect;
            if (playerSlot == 2 && active.secondary != null && active.secondary.enabled)
                return active.secondary.rect;
        }
        return playerSlot == 1
            ? new Rect(0, 0, 0.5f, 1)
            : new Rect(0.5f, 0, 0.5f, 1);
    }

    public static Camera GetCameraForPlayer(int playerSlot)
    {
        if (active == null) return Camera.main;
        if (playerSlot == 2 && active.secondary != null && active.secondary.enabled)
            return active.secondary;
        return active.primary != null ? active.primary : Camera.main;
    }

    private void RefreshPlayers()
    {
        players = PlayerController.Instances
            .Where(player => player != null && player.gameObject.activeInHierarchy && player.IsPlaying)
            .OrderBy(player => player.PlayerSlot)
            .Take(2)
            .ToArray();
    }

    private void SetSharedView()
    {
        splitView = false;
        primary.rect = new Rect(0, 0, 1, 1);
        if (secondary != null) secondary.enabled = false;
    }

    private void SetSplitView()
    {
        splitView = true;
        if (secondary == null)
        {
            var clone = new GameObject("Player 2 Camera");
            secondary = clone.AddComponent<Camera>();
            secondary.CopyFrom(primary);
            secondary.tag = "Untagged";
        }
        primary.rect = new Rect(0, 0, 0.5f, 1);
        secondary.rect = new Rect(0.5f, 0, 0.5f, 1);
        secondary.enabled = true;
    }

    private void OnGUI()
    {
        if (!splitView) return;
        var previousColor = GUI.color;
        GUI.color = Color.black;
        var thickness = Mathf.Max(2f, Screen.width / 640f);
        GUI.DrawTexture(new Rect(Screen.width * .5f - thickness * .5f, 0f, thickness, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void Follow(Camera targetCamera, Vector3 target)
    {
        if (targetCamera == null) return;
        var desired = new Vector3(target.x, target.y, targetCamera.transform.position.z);
        targetCamera.transform.position = desired;
        targetCamera.orthographicSize = gameplayOrthographicSize;
    }
}
