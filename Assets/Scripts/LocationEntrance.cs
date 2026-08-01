using UnityEngine;

public sealed class LocationEntrance : MonoBehaviour
{
    [SerializeField] private string entranceId = "entrance";
    [SerializeField] private string locationId = "room";
    [SerializeField] private Vector2 arrivalOffset;

    public string EntranceId => entranceId;
    public string LocationId => locationId;
    public Vector2 ArrivalPosition => transform.TransformPoint(arrivalOffset);

    private void OnEnable()
    {
        LocationTransitionService.RegisterEntrance(this);
    }

    private void OnDisable()
    {
        LocationTransitionService.UnregisterEntrance(this);
    }

    public void Configure(string newEntranceId, string newLocationId, Vector2 newArrivalOffset = default)
    {
        LocationTransitionService.UnregisterEntrance(this);
        entranceId = Normalize(newEntranceId, "entrance");
        locationId = Normalize(newLocationId, "room");
        arrivalOffset = newArrivalOffset;
        if (isActiveAndEnabled) LocationTransitionService.RegisterEntrance(this);
    }

    private static string Normalize(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        entranceId = Normalize(entranceId, "entrance");
        locationId = Normalize(locationId, "room");
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(ArrivalPosition, 0.2f);
        Gizmos.DrawLine(transform.position, ArrivalPosition);
    }
#endif
}
