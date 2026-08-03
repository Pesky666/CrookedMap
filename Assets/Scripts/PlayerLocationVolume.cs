using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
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

    [Header("Runtime Outline")]
    [SerializeField] private Color outlineColor = Color.white;
    [SerializeField, Min(0.01f)] private float outlineWidth = 0.06f;
    [SerializeField] private int outlineSortingOrder = 10;

    private LineRenderer outline;
    private Material outlineMaterial;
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
        if (outline != null)
        {
            outline.enabled = true;
            RefreshRuntimeOutline();
        }
    }

    private void OnDisable()
    {
        volumes.Remove(this);
        if (outline != null) outline.enabled = false;
    }

    private void Awake()
    {
        var locationCollider = GetComponent<Collider2D>();
        locationCollider.isTrigger = true;
        ConfigureRuntimeOutline(locationCollider);
    }

    private void OnDestroy()
    {
        volumes.Remove(this);
        if (outlineMaterial != null) Destroy(outlineMaterial);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        other.GetComponent<PlayerController>()?.SetLocation(locationId);
    }

    public void RefreshRuntimeOutline()
    {
        var locationCollider = GetComponent<Collider2D>();
        if (locationCollider != null) ConfigureRuntimeOutline(locationCollider);
    }

    public Vector2 ClampWorldPosition(Vector2 worldPosition, Vector2 padding)
    {
        var bounds = WorldBounds;
        var minimum = (Vector2)bounds.min + padding;
        var maximum = (Vector2)bounds.max - padding;
        if (minimum.x > maximum.x) minimum.x = maximum.x = bounds.center.x;
        if (minimum.y > maximum.y) minimum.y = maximum.y = bounds.center.y;
        return new Vector2(
            Mathf.Clamp(worldPosition.x, minimum.x, maximum.x),
            Mathf.Clamp(worldPosition.y, minimum.y, maximum.y));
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

    private void ConfigureRuntimeOutline(Collider2D locationCollider)
    {
        outline = GetComponent<LineRenderer>();
        if (outline == null) outline = gameObject.AddComponent<LineRenderer>();
        outline.loop = true;
        outline.startWidth = outlineWidth;
        outline.endWidth = outlineWidth;
        outline.startColor = outlineColor;
        outline.endColor = outlineColor;
        outline.alignment = LineAlignment.View;
        outline.textureMode = LineTextureMode.Stretch;
        outline.numCapVertices = 0;
        outline.numCornerVertices = 0;
        outline.sortingOrder = outlineSortingOrder;

        if (outline.sharedMaterial == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                outlineMaterial = new Material(shader)
                {
                    name = $"{name} Location Outline",
                    hideFlags = HideFlags.HideAndDontSave
                };
                outline.sharedMaterial = outlineMaterial;
            }
        }

        if (locationCollider is BoxCollider2D box)
        {
            var half = box.size * 0.5f;
            outline.useWorldSpace = false;
            outline.positionCount = 4;
            outline.SetPosition(0, box.offset + new Vector2(-half.x, -half.y));
            outline.SetPosition(1, box.offset + new Vector2(-half.x, half.y));
            outline.SetPosition(2, box.offset + new Vector2(half.x, half.y));
            outline.SetPosition(3, box.offset + new Vector2(half.x, -half.y));
            return;
        }

        if (locationCollider is PolygonCollider2D polygon && polygon.pathCount > 0)
        {
            var points = polygon.GetPath(0);
            outline.useWorldSpace = false;
            outline.positionCount = points.Length;
            for (var index = 0; index < points.Length; index++)
                outline.SetPosition(index, points[index] + polygon.offset);
            return;
        }

        var bounds = locationCollider.bounds;
        outline.useWorldSpace = true;
        outline.positionCount = 4;
        outline.SetPosition(0, new Vector2(bounds.min.x, bounds.min.y));
        outline.SetPosition(1, new Vector2(bounds.min.x, bounds.max.y));
        outline.SetPosition(2, new Vector2(bounds.max.x, bounds.max.y));
        outline.SetPosition(3, new Vector2(bounds.max.x, bounds.min.y));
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

    private static LocationMusicDirector GetOrCreate()
    {
        if (instance != null) return instance;
        foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!candidate.name.Equals("MUSIC", StringComparison.OrdinalIgnoreCase)) continue;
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
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void PlayLoop(AudioClip clip)
    {
        if (source == null) return;
        if (source.clip == clip && source.isPlaying) return;
        source.clip = clip;
        source.loop = true;
        source.Play();
    }
}
