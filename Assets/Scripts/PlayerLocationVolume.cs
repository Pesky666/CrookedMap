using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerLocationVolume : MonoBehaviour
{
    private static readonly List<PlayerLocationVolume> volumes = new();

    [SerializeField] private string locationId = "room";
    [SerializeField] private string displayName;
    [Header("Music")]
    [Tooltip("Looping background music for this location. Shared clips continue without restarting between locations.")]
    [SerializeField] private AudioClip themeTune;
    [Header("First Entry Dialogue")]
    [SerializeField, TextArea(2, 4)] private string firstEntrySentence;

    private bool firstEntryDialogueShown;

    public string LocationId => locationId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName)
        ? FormatDisplayName(locationId)
        : displayName.Trim();
    public Bounds WorldBounds => CalculateWorldBounds();
    public AudioClip ThemeTune => themeTune;

    public void ShowFirstEntryDialogue()
    {
        if (firstEntryDialogueShown || string.IsNullOrWhiteSpace(firstEntrySentence)) return;
        firstEntryDialogueShown = true;
        LocationDialogueTrigger.ShowLocationEntry(firstEntrySentence);
    }

    private void OnEnable()
    {
        if (!volumes.Contains(this)) volumes.Add(this);
        DisableRuntimeOutline();
    }

    private void OnDisable()
    {
        volumes.Remove(this);
    }

    private void Awake()
    {
        var locationCollider = GetComponent<Collider2D>();
        if (locationCollider == null)
        {
            Debug.LogWarning($"Location '{name}' has no authored Collider2D. Add one to define its area and trigger location arrival.", this);
            return;
        }

        // Location volumes are sensing areas only. Physical room walls are authored separately.
        locationCollider.isTrigger = true;
        DisableRuntimeOutline();
    }

    private void OnDestroy()
    {
        volumes.Remove(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponent<PlayerController>()?.SetLocation(locationId);
    }

    public void RefreshRuntimeOutline()
    {
        DisableRuntimeOutline();
    }

    public static bool TryGet(string id, out PlayerLocationVolume volume)
    {
        volume = null;
        if (string.IsNullOrWhiteSpace(id)) return false;
        foreach (var candidate in volumes)
        {
            if (candidate == null || !candidate.isActiveAndEnabled) continue;
            if (!candidate.locationId.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            volume = candidate;
            return true;
        }
        return false;
    }

    public static bool TryFindContaining(Vector2 worldPosition, out PlayerLocationVolume volume)
    {
        volume = null;
        var smallestArea = float.PositiveInfinity;
        foreach (var candidate in volumes)
        {
            if (candidate == null || !candidate.isActiveAndEnabled) continue;
            var bounds = candidate.WorldBounds;
            if (!bounds.Contains(worldPosition)) continue;
            var area = bounds.size.x * bounds.size.y;
            if (area >= smallestArea) continue;
            volume = candidate;
            smallestArea = area;
        }
        return volume != null;
    }

    public static bool TryFindClosest(Vector2 worldPosition, out PlayerLocationVolume volume)
    {
        volume = null;
        var closestDistance = float.PositiveInfinity;
        foreach (var candidate in volumes)
        {
            if (candidate == null || !candidate.isActiveAndEnabled) continue;
            var distance = candidate.WorldBounds.SqrDistance(worldPosition);
            if (distance >= closestDistance) continue;
            volume = candidate;
            closestDistance = distance;
        }
        return volume != null;
    }

    public static string FormatDisplayName(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return "Unknown Location";
        var words = id.Trim().Split('_', StringSplitOptions.RemoveEmptyEntries);
        var firstWord = 0;
        if (words.Length > 1 && words[0].StartsWith("EP", StringComparison.OrdinalIgnoreCase))
            firstWord = 1;
        var displayWords = new List<string>();
        for (var index = firstWord; index < words.Length; index++)
        {
            var lower = words[index].ToLowerInvariant();
            displayWords.Add(char.ToUpperInvariant(lower[0]) + lower.Substring(1));
        }
        return displayWords.Count == 0 ? id.Trim() : string.Join(" ", displayWords);
    }

    private void DisableRuntimeOutline()
    {
        var existingOutline = GetComponent<LineRenderer>();
        if (existingOutline != null) existingOutline.enabled = false;
    }

    private Bounds CalculateWorldBounds()
    {
        var locationCollider = GetComponent<Collider2D>();
        if (locationCollider is BoxCollider2D box)
        {
            var half = box.size * 0.5f;
            return BoundsFromLocalPoints(new[]
            {
                box.offset + new Vector2(-half.x, -half.y),
                box.offset + new Vector2(-half.x, half.y),
                box.offset + new Vector2(half.x, half.y),
                box.offset + new Vector2(half.x, -half.y)
            });
        }

        if (locationCollider is PolygonCollider2D polygon && polygon.pathCount > 0)
        {
            var allPoints = new List<Vector2>();
            for (var pathIndex = 0; pathIndex < polygon.pathCount; pathIndex++)
            {
                foreach (var point in polygon.GetPath(pathIndex)) allPoints.Add(point + polygon.offset);
            }
            return BoundsFromLocalPoints(allPoints);
        }

        if (locationCollider != null && locationCollider.enabled) return locationCollider.bounds;
        return new Bounds(transform.position, Vector3.zero);
    }

    private Bounds BoundsFromLocalPoints(IReadOnlyList<Vector2> localPoints)
    {
        if (localPoints.Count == 0) return new Bounds(transform.position, Vector3.zero);
        var first = transform.TransformPoint(localPoints[0]);
        var bounds = new Bounds(first, Vector3.zero);
        for (var index = 1; index < localPoints.Count; index++)
            bounds.Encapsulate(transform.TransformPoint(localPoints[index]));
        return bounds;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            var previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.25f, 1f, 0.35f);
            Gizmos.DrawWireCube(box.offset, box.size);
            Gizmos.matrix = previousMatrix;
            return;
        }

        var locationCollider = GetComponent<Collider2D>();
        if (locationCollider == null) return;
        Gizmos.color = new Color(0.25f, 1f, 0.35f);
        Gizmos.DrawWireCube(locationCollider.bounds.center, locationCollider.bounds.size);
    }
#endif
}

/// <summary>Owns the single shared background-music source on the scene's MUSIC object.</summary>
public sealed class LocationMusicDirector : MonoBehaviour
{
    private static LocationMusicDirector instance;
    private AudioSource source;
    private bool endingPlaying;
    private bool armWrestleOverride;

    public static void PlayTheme(AudioClip clip)
    {
        if (clip == null) return;
        var director = GetOrCreate();
        if (director == null || director.endingPlaying || director.armWrestleOverride) return;
        director.PlayLoop(clip);
    }

    public static void BeginArmWrestleTheme()
    {
        var director = GetOrCreate();
        if (director == null || director.endingPlaying) return;
        var discoCat = Resources.Load<AudioClip>("Music/Komiku - Disco Cat");
        if (discoCat == null) return;
        director.armWrestleOverride = true;
        director.PlayLoop(discoCat);
    }

    public static void EndArmWrestleTheme(PlayerController player)
    {
        var director = GetOrCreate();
        if (director == null || director.endingPlaying) return;
        director.armWrestleOverride = false;
        if (player != null && PlayerLocationVolume.TryGet(player.CurrentLocationId, out var location) &&
            location.ThemeTune != null)
            director.PlayLoop(location.ThemeTune);
    }

    public static void PlayEnding()
    {
        var director = GetOrCreate();
        if (director == null) return;
        var ending = Resources.Load<AudioClip>("Music/Komiku - Ending");
        if (ending == null)
        {
            Debug.LogWarning("Ending music was not found at Resources/Music/Komiku - Ending.");
            return;
        }
        director.endingPlaying = true;
        director.PlayLoop(ending);
    }

    /// <summary>Clears temporary ending/minigame audio before a complete run restart.</summary>
    public static void ResetForNewRun()
    {
        if (instance == null) return;
        instance.endingPlaying = false;
        instance.armWrestleOverride = false;
        if (instance.source == null) return;
        instance.source.Stop();
        instance.source.clip = null;
    }

    private static LocationMusicDirector GetOrCreate()
    {
        if (instance != null && instance.transform.parent == null) return instance;
        if (instance != null) instance = null;
        foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            // MUSIC is a scene service root. UI labels named "Music" must never become it.
            if (candidate.parent != null || !candidate.name.Equals("MUSIC", StringComparison.OrdinalIgnoreCase)) continue;
            instance = candidate.GetComponent<LocationMusicDirector>();
            if (instance == null) instance = candidate.gameObject.AddComponent<LocationMusicDirector>();
            return instance;
        }

        var musicObject = new GameObject("MUSIC");
        instance = musicObject.AddComponent<LocationMusicDirector>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = AudioVolumeSettings.MusicVolume;
        AudioVolumeSettings.MusicChanged += SetMusicVolume;
    }

    private void OnDestroy()
    {
        AudioVolumeSettings.MusicChanged -= SetMusicVolume;
        if (instance == this) instance = null;
    }

    private void SetMusicVolume(float volume)
    {
        if (source != null) source.volume = volume;
    }

    private void PlayLoop(AudioClip clip)
    {
        if (source == null) return;
        source.volume = AudioVolumeSettings.MusicVolume;
        if (source.clip == clip && source.isPlaying) return;
        source.clip = clip;
        source.loop = true;
        source.Play();
    }
}
