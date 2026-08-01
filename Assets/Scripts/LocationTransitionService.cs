using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class LocationTransitionService : MonoBehaviour
{
    private static readonly Dictionary<string, LocationEntrance> entrances =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<PlayerController, float> nextTravelTime = new();

    public static LocationTransitionService Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<LocationTransitionService>() != null) return;
        new GameObject("Location Transitions").AddComponent<LocationTransitionService>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        RefreshEntrances();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        entrances.Clear();
        nextTravelTime.Clear();
    }

    public static void RegisterEntrance(LocationEntrance entrance)
    {
        if (entrance == null || string.IsNullOrWhiteSpace(entrance.EntranceId)) return;
        if (entrances.TryGetValue(entrance.EntranceId, out var existing) && existing != entrance)
        {
            Debug.LogError(
                $"Duplicate location entrance ID '{entrance.EntranceId}'. IDs must be unique per scene.",
                entrance);
            return;
        }
        entrances[entrance.EntranceId] = entrance;
    }

    public static void UnregisterEntrance(LocationEntrance entrance)
    {
        if (entrance == null || string.IsNullOrWhiteSpace(entrance.EntranceId)) return;
        if (entrances.TryGetValue(entrance.EntranceId, out var registered) && registered == entrance)
            entrances.Remove(entrance.EntranceId);
    }

    public static bool TryTravel(
        PlayerController player,
        string destinationEntranceId,
        float retriggerDelay = 0.2f)
    {
        if (player == null || string.IsNullOrWhiteSpace(destinationEntranceId)) return false;
        if (nextTravelTime.TryGetValue(player, out var allowedAt) && Time.unscaledTime < allowedAt)
            return false;
        if (!TryGetEntrance(destinationEntranceId, out var destination))
        {
            Debug.LogWarning($"Location entrance '{destinationEntranceId}' was not found.", player);
            return false;
        }

        player.Teleport(destination.ArrivalPosition);
        player.SetLocation(destination.LocationId);
        nextTravelTime[player] = Time.unscaledTime + Mathf.Max(0f, retriggerDelay);
        return true;
    }

    public static bool TryGetEntrance(string entranceId, out LocationEntrance entrance)
    {
        entrance = null;
        if (string.IsNullOrWhiteSpace(entranceId)) return false;
        if (entrances.TryGetValue(entranceId.Trim(), out entrance) && entrance != null) return true;
        RefreshEntrances();
        return entrances.TryGetValue(entranceId.Trim(), out entrance) && entrance != null;
    }

    private static void RefreshEntrances()
    {
        entrances.Clear();
        foreach (var entrance in FindObjectsByType<LocationEntrance>(FindObjectsInactive.Exclude))
            RegisterEntrance(entrance);
    }
}
