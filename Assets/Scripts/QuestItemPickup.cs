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
    [Header("Audio")]
    [SerializeField] private AudioClip pickupClip;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        pickupClip ??= Resources.Load<AudioClip>("SFX/PickUp");
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        pickupClip ??= Resources.Load<AudioClip>("SFX/PickUp");
    }
#endif

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var inventory = other.GetComponent<InventoryManager>() ?? other.GetComponentInParent<InventoryManager>();
        if (inventory == null) return;
        var spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        var icon = spriteRenderer != null ? spriteRenderer.sprite : null;
        if (!inventory.AddItem(itemId, itemName, itemDescription, icon)) return;
        var player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
        player?.PlayOneShot(pickupClip, 0.7f);
        if (!string.IsNullOrWhiteSpace(completesTaskId))
            TaskListManager.Instance?.CompleteTask(completesTaskId, player);
        gameObject.SetActive(false);
    }
}
