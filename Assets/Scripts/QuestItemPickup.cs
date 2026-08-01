using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class QuestItemPickup : MonoBehaviour
{
    [Header("Inventory Item")]
    [SerializeField] private string itemId = "RAKE";
    [SerializeField] private string itemName = "RAKE";
    [SerializeField, TextArea(2, 3)] private string itemDescription = "A USEFUL THING TO HAVE AROUND.";

    [Header("Optional Task Progress")]
    [Tooltip("Task completed when this item is collected. Leave blank for none.")]
    [SerializeField] private string completesTaskId = "FIND_RAKE";

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var inventory = other.GetComponent<InventoryManager>() ?? other.GetComponentInParent<InventoryManager>();
        if (inventory == null) return;
        var spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        var icon = spriteRenderer != null ? spriteRenderer.sprite : null;
        if (!inventory.AddItem(itemId, itemName, itemDescription, icon)) return;
        if (!string.IsNullOrWhiteSpace(completesTaskId))
            TaskListManager.Instance?.CompleteTask(completesTaskId);
        gameObject.SetActive(false);
    }
}
