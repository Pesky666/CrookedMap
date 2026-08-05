using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public sealed class CuttableGrass : MonoBehaviour
{
    [Header("Hidden Discovery")]
    [Tooltip("When enabled, cutting this grass reveals the assigned object after every player has left this tile.")]
    [SerializeField] private bool revealObjectAfterPlayerLeaves;
    [Tooltip("For example, assign a dungeon entrance. It is hidden when the scene starts.")]
    [SerializeField] private GameObject objectToReveal;

    private Collider2D grassCollider;
    private SpriteRenderer[] renderers;
    private Bounds tileBounds;
    private bool cut;
    private bool waitingToReveal;

    private void Awake()
    {
        grassCollider = GetComponent<Collider2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);

        if (!revealObjectAfterPlayerLeaves) return;
        if (objectToReveal == null)
        {
            Debug.LogError(
                $"CUTTABLE GRASS SETUP ERROR in scene '{gameObject.scene.name}': '{name}' has " +
                "Reveal Object After Player Leaves enabled, but Object To Reveal is not assigned.",
                this);
            return;
        }

        if (objectToReveal == gameObject || transform.IsChildOf(objectToReveal.transform))
        {
            Debug.LogError(
                $"CUTTABLE GRASS SETUP ERROR in scene '{gameObject.scene.name}': '{name}' cannot " +
                "reveal itself or one of its parent objects.",
                this);
            objectToReveal = null;
            return;
        }

        objectToReveal.SetActive(false);
    }

    private void Update()
    {
        if (!waitingToReveal || IsAnyPlayerOnTile()) return;
        waitingToReveal = false;
        objectToReveal.SetActive(true);
    }

    public void TakeDamage(int amount)
    {
        if (cut || amount <= 0) return;
        cut = true;
        tileBounds = grassCollider.bounds;

        foreach (var spriteRenderer in renderers)
            spriteRenderer.enabled = false;
        grassCollider.enabled = false;

        if (revealObjectAfterPlayerLeaves && objectToReveal != null)
            waitingToReveal = true;
    }

    private bool IsAnyPlayerOnTile()
    {
        var players = FindObjectsByType<PlayerController>(FindObjectsInactive.Exclude);
        foreach (var player in players)
        {
            if (!player.IsPlaying) continue;
            var playerColliders = player.GetComponentsInChildren<Collider2D>();
            foreach (var playerCollider in playerColliders)
                if (playerCollider.enabled && tileBounds.Intersects(playerCollider.bounds))
                    return true;
        }
        return false;
    }
}
