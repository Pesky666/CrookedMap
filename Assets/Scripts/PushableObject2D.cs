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

    private Rigidbody2D body;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        ApplySettings();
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
