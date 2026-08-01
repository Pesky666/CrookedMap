using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class LocationPortal : MonoBehaviour
{
    [SerializeField] private string destinationEntranceId = "entrance";
    [SerializeField, Min(0f)] private float retriggerDelay = 0.2f;

    [Header("Runtime Outline")]
    [SerializeField] private Color outlineColor = Color.red;
    [SerializeField, Min(0.01f)] private float outlineWidth = 0.08f;
    [SerializeField] private int outlineSortingOrder = 11;

    private LineRenderer outline;
    private Material outlineMaterial;

    public string DestinationEntranceId => destinationEntranceId;

    private void Awake()
    {
        var portalCollider = GetComponent<Collider2D>();
        portalCollider.isTrigger = true;
        ConfigureRuntimeOutline(portalCollider);
    }

    private void OnDestroy()
    {
        if (outlineMaterial != null) Destroy(outlineMaterial);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.IsPlaying) return;
        TryTravel(player);
    }

    public bool TryTravel(PlayerController player)
    {
        return LocationTransitionService.TryTravel(player, destinationEntranceId, retriggerDelay);
    }

    public void Configure(string newDestinationEntranceId, float newRetriggerDelay = 0.2f)
    {
        destinationEntranceId = string.IsNullOrWhiteSpace(newDestinationEntranceId)
            ? "entrance"
            : newDestinationEntranceId.Trim();
        retriggerDelay = Mathf.Max(0f, newRetriggerDelay);
    }

    public void RefreshRuntimeOutline()
    {
        var portalCollider = GetComponent<Collider2D>();
        if (portalCollider != null) ConfigureRuntimeOutline(portalCollider);
    }

    private void ConfigureRuntimeOutline(Collider2D portalCollider)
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
                    name = $"{name} Exit Outline",
                    hideFlags = HideFlags.HideAndDontSave
                };
                outline.sharedMaterial = outlineMaterial;
            }
        }

        if (portalCollider is BoxCollider2D box)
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

        var bounds = portalCollider.bounds;
        outline.useWorldSpace = true;
        outline.positionCount = 4;
        outline.SetPosition(0, new Vector2(bounds.min.x, bounds.min.y));
        outline.SetPosition(1, new Vector2(bounds.min.x, bounds.max.y));
        outline.SetPosition(2, new Vector2(bounds.max.x, bounds.max.y));
        outline.SetPosition(3, new Vector2(bounds.max.x, bounds.min.y));
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        destinationEntranceId = string.IsNullOrWhiteSpace(destinationEntranceId)
            ? "entrance"
            : destinationEntranceId.Trim();
        retriggerDelay = Mathf.Max(0f, retriggerDelay);
    }

    private void OnDrawGizmos()
    {
        DrawColliderGizmo(Color.red);
    }

    private void DrawColliderGizmo(Color color)
    {
        var box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            var previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = color;
            Gizmos.DrawWireCube(box.offset, box.size);
            Gizmos.matrix = previousMatrix;
            return;
        }

        var portalCollider = GetComponent<Collider2D>();
        if (portalCollider == null) return;
        Gizmos.color = color;
        Gizmos.DrawWireCube(portalCollider.bounds.center, portalCollider.bounds.size);
    }
#endif
}
