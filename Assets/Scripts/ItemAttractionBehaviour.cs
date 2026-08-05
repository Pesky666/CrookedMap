using UnityEngine;

/// <summary>Moves an enemy toward Players in the same location who hold a configured item.</summary>
[RequireComponent(typeof(EnemyBehaviour))]
public sealed class ItemAttractionBehaviour : MonoBehaviour
{
    [Header("Attraction Condition")]
    [SerializeField] private string requiredItemId = "RAT_RING";
    [SerializeField] private bool restrictToCharacter;
    [SerializeField] private PlayerCharacter requiredCharacter = PlayerCharacter.Pip;
    [SerializeField] private bool onlySameLocation = true;
    [Header("Movement")]
    [SerializeField, Min(0f)] private float attractionSpeed = 1.6f;
    [SerializeField, Min(0f)] private float stoppingDistance = 0.65f;

    private EnemyBehaviour enemy;

    private void Awake() => enemy = GetComponent<EnemyBehaviour>();

    private void FixedUpdate()
    {
        var target = FindNearestEligiblePlayer();
        if (target == null)
        {
            enemy.ClearMovementOverride();
            return;
        }
        enemy.SetMovementOverride(target.transform.position, attractionSpeed, stoppingDistance);
    }

    private PlayerController FindNearestEligiblePlayer()
    {
        PlayerController nearest = null;
        var nearestDistance = float.MaxValue;
        foreach (var candidate in PlayerController.Instances)
        {
            if (candidate == null || !candidate.IsPlaying || candidate.Inventory == null) continue;
            if (restrictToCharacter && candidate.Character != requiredCharacter) continue;
            if (!candidate.Inventory.HasItem(requiredItemId)) continue;
            if (onlySameLocation && !string.Equals(candidate.CurrentLocationId, GetLocationId(), System.StringComparison.OrdinalIgnoreCase)) continue;
            var distance = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = candidate;
            nearestDistance = distance;
        }
        return nearest;
    }

    private string GetLocationId()
    {
        foreach (var volume in FindObjectsByType<PlayerLocationVolume>(FindObjectsInactive.Exclude))
            if (volume.TryGetComponent<Collider2D>(out var collider) && collider.OverlapPoint(transform.position))
                return volume.LocationId;
        return string.Empty;
    }
}
