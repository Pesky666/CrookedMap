using UnityEngine;

/// <summary>
/// Makes a dynamic Rigidbody2D behave like a heavy, slow floor object.
/// Players push it through ordinary collision contact; no extra input is required.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public sealed class PushableObject2D : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float maximumPushSpeed = 0.7f;
    [SerializeField, Min(0f)] private float linearDamping = 14f;
    [SerializeField, Min(0.01f)] private float mass = 5f;
    [SerializeField] private bool clampToStartingLocation = true;

    private Rigidbody2D body;
    private Collider2D objectCollider;
    private PlayerLocationVolume startingLocation;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        objectCollider = GetComponent<Collider2D>();
        ApplySettings();
    }

    private void Start()
    {
        if (!clampToStartingLocation) return;
        if (!PlayerLocationVolume.TryFindContaining(body.position, out startingLocation))
            PlayerLocationVolume.TryFindClosest(body.position, out startingLocation);
        ClampToStartingLocation();
    }

    private void OnValidate()
    {
        maximumPushSpeed = Mathf.Max(0.05f, maximumPushSpeed);
        linearDamping = Mathf.Max(0f, linearDamping);
        mass = Mathf.Max(0.01f, mass);

        var validatedBody = GetComponent<Rigidbody2D>();
        if (validatedBody != null) ApplySettings(validatedBody);
    }

    private void FixedUpdate()
    {
        if (body == null) return;
        body.linearVelocity = Vector2.ClampMagnitude(body.linearVelocity, maximumPushSpeed);
        body.angularVelocity = 0f;
        ClampToStartingLocation();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<PlayerController>() == null) return;
        ClampToStartingLocation();
    }

    private void ClampToStartingLocation()
    {
        if (!clampToStartingLocation || startingLocation == null || body == null) return;

        var padding = objectCollider != null ? (Vector2)objectCollider.bounds.extents : Vector2.zero;
        var current = body.position;
        var clamped = startingLocation.ClampWorldPosition(current, padding);
        if (clamped == current) return;

        var velocity = body.linearVelocity;
        if (!Mathf.Approximately(clamped.x, current.x)) velocity.x = 0f;
        if (!Mathf.Approximately(clamped.y, current.y)) velocity.y = 0f;
        body.linearVelocity = velocity;
        body.position = clamped;
    }

    private void ApplySettings()
    {
        ApplySettings(body);
    }

    private void ApplySettings(Rigidbody2D targetBody)
    {
        targetBody.bodyType = RigidbodyType2D.Dynamic;
        targetBody.gravityScale = 0f;
        targetBody.mass = mass;
        targetBody.linearDamping = linearDamping;
        targetBody.freezeRotation = true;
        targetBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        targetBody.interpolation = RigidbodyInterpolation2D.Interpolate;
    }
}
