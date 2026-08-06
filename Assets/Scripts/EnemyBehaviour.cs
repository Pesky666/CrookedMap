using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class EnemyBehaviour : MonoBehaviour
{
    public enum PatrolRoute
    {
        AToBToA,
        AToBLoop
    }

    public event System.Action<EnemyBehaviour> Died;
    [SerializeField, Min(1)] private int maximumHealth = 3;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.09f;
    [SerializeField] private Color flashColor = Color.white;
    [Header("Contact Attack")]
    [SerializeField] private bool contactAttackEnabled = true;
    [SerializeField, Min(0f)] private float contactAttackPauseSeconds = 0.25f;
    [Header("Optional Patrol")]
    [SerializeField] private bool patrolEnabled;
    [SerializeField] private PatrolRoute patrolRoute = PatrolRoute.AToBToA;
    [SerializeField] private GameObject patrolPointA;
    [SerializeField] private GameObject patrolPointB;
    [SerializeField, Min(0f)] private float patrolSpeed = 1f;
    [SerializeField, Min(0.001f)] private float arrivalDistance = 0.02f;
    [Header("Behaviour Phase")]
    [Tooltip("How often this enemy runs its authored behaviour phase event. Set to 0 to disable phases.")]
    [SerializeField, Min(0f)] private float behaviourPhaseSeconds = 1f;
    [SerializeField] private bool runBehaviourPhaseOnStart = true;
    [SerializeField] private UnityEvent onBehaviourPhase;
    [Header("Optional Task Progress")]
    [SerializeField] private string progressTaskIdOnDeath;
    [SerializeField, Min(1)] private int progressAmountOnDeath = 1;

    private SpriteRenderer spriteRenderer;
    private BoxCollider2D enemyCollider;
    private Rigidbody2D body;
    private Color normalColor;
    private Coroutine flashRoutine;
    private int currentHealth;
    private GameObject currentPatrolTarget;
    private bool hasMovementOverride;
    private Vector2 movementOverrideTarget;
    private float movementOverrideSpeed;
    private float movementOverrideStoppingDistance;
    private float nextBehaviourPhaseAt;
    private float attackingUntil;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        enemyCollider = GetComponent<BoxCollider2D>();
        // Enemy prefab instances may have visual/collider overrides. Combat enemies
        // always need a solid, normal BoxCollider2D body for Player movement to block.
        // Enemies attack through trigger contact; they must never physically shove a Player.
        enemyCollider.isTrigger = true;
        enemyCollider.edgeRadius = 0f;
        body.simulated = true;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        normalColor = spriteRenderer.color;
        currentHealth = maximumHealth;
        currentPatrolTarget = patrolPointB;
        nextBehaviourPhaseAt = Time.time + (runBehaviourPhaseOnStart ? 0f : behaviourPhaseSeconds);
    }

    private void FixedUpdate()
    {
        if (Time.time < attackingUntil) return;
        if (hasMovementOverride)
        {
            // Attraction and other overrides suspend the complete patrol phase,
            // including A-to-B loop respawn/despawn, for their whole duration.
            var overrideNextPosition = Vector2.MoveTowards(
                body.position,
                movementOverrideTarget,
                movementOverrideSpeed * Time.fixedDeltaTime);
            if (Vector2.Distance(overrideNextPosition, movementOverrideTarget) > movementOverrideStoppingDistance)
                body.MovePosition(overrideNextPosition);
            return;
        }
        RunBehaviourPhaseIfDue();
        if (!patrolEnabled || patrolSpeed <= 0f || patrolPointA == null || patrolPointB == null)
            return;

        if (currentPatrolTarget == null)
        {
            // A-to-B loop waits at B until its next timed phase restarts at A.
            if (patrolRoute == PatrolRoute.AToBLoop) return;
            currentPatrolTarget = patrolPointB;
        }

        var targetPosition = (Vector2)currentPatrolTarget.transform.position;
        var nextPosition = Vector2.MoveTowards(body.position, targetPosition, patrolSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);

        if (Vector2.Distance(nextPosition, targetPosition) > arrivalDistance) return;
        if (currentPatrolTarget == patrolPointB && patrolRoute == PatrolRoute.AToBLoop)
        {
            currentPatrolTarget = null;
            SetVisible(false);
            return;
        }
        currentPatrolTarget = currentPatrolTarget == patrolPointA ? patrolPointB : patrolPointA;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!contactAttackEnabled || !other.CompareTag("Player")) return;
        attackingUntil = Time.time + contactAttackPauseSeconds;
    }

    private void RunBehaviourPhaseIfDue()
    {
        if (behaviourPhaseSeconds <= 0f || Time.time < nextBehaviourPhaseAt) return;
        if (patrolEnabled && patrolRoute == PatrolRoute.AToBLoop && patrolPointA != null && patrolPointB != null)
        {
            body.position = patrolPointA.transform.position;
            currentPatrolTarget = patrolPointB;
            SetVisible(true);
        }
        onBehaviourPhase?.Invoke();
        // Advance from the previous deadline, avoiding cadence drift on a slow frame.
        do nextBehaviourPhaseAt += behaviourPhaseSeconds;
        while (nextBehaviourPhaseAt <= Time.time);
    }

    /// <summary>Temporarily replaces authored patrol with movement toward an authored gameplay target.</summary>
    public void SetMovementOverride(Vector2 target, float speed, float stoppingDistance)
    {
        SetVisible(true);
        hasMovementOverride = true;
        movementOverrideTarget = target;
        movementOverrideSpeed = Mathf.Max(0f, speed);
        movementOverrideStoppingDistance = Mathf.Max(0f, stoppingDistance);
    }

    public void ClearMovementOverride()
    {
        hasMovementOverride = false;
    }

    private void SetVisible(bool visible)
    {
        if (spriteRenderer != null) spriteRenderer.enabled = visible;
        if (enemyCollider != null) enemyCollider.enabled = visible;
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || currentHealth <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (currentHealth == 0)
        {
            Die();
            return;
        }

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());
    }

    private IEnumerator Flash()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        spriteRenderer.color = normalColor;
        flashRoutine = null;
    }

    private void Die()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        if (!string.IsNullOrWhiteSpace(progressTaskIdOnDeath) && TaskListManager.Instance != null)
            TaskListManager.Instance.AddProgress(progressTaskIdOnDeath, progressAmountOnDeath);
        Died?.Invoke(this);
        Destroy(gameObject);
    }
}
