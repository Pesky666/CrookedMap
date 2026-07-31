using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class EnemyBehaviour : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximumHealth = 3;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.09f;
    [SerializeField] private Color flashColor = Color.white;
    [Header("Optional Patrol")]
    [SerializeField] private bool patrolEnabled;
    [SerializeField] private GameObject patrolPointA;
    [SerializeField] private GameObject patrolPointB;
    [SerializeField, Min(0f)] private float patrolSpeed = 1f;
    [SerializeField, Min(0.001f)] private float arrivalDistance = 0.02f;
    [Header("Optional Task Progress")]
    [SerializeField] private string progressTaskIdOnDeath;
    [SerializeField, Min(1)] private int progressAmountOnDeath = 1;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private Color normalColor;
    private Coroutine flashRoutine;
    private int currentHealth;
    private GameObject currentPatrolTarget;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        normalColor = spriteRenderer.color;
        currentHealth = maximumHealth;
        currentPatrolTarget = patrolPointB;
    }

    private void FixedUpdate()
    {
        if (!patrolEnabled || patrolSpeed <= 0f || patrolPointA == null || patrolPointB == null)
            return;

        if (currentPatrolTarget == null)
            currentPatrolTarget = patrolPointB;

        var targetPosition = (Vector2)currentPatrolTarget.transform.position;
        var nextPosition = Vector2.MoveTowards(body.position, targetPosition, patrolSpeed * Time.fixedDeltaTime);
        body.MovePosition(nextPosition);

        if (Vector2.Distance(nextPosition, targetPosition) <= arrivalDistance)
            currentPatrolTarget = currentPatrolTarget == patrolPointA ? patrolPointB : patrolPointA;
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
        Destroy(gameObject);
    }
}
