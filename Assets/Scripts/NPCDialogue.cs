using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class NPCDialogue : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField, TextArea(2, 4)]
    private string dialogue = "HELLO. I AM EXTREMELY BUSY STANDING HERE.";
    [SerializeField, TextArea(2, 4)]
    private string completedDialogue = "THANK YOU. I WILL TREASURE THIS UNTIL I LOSE IT AGAIN.";

    [Header("Inspector Quest (Overrides Episode)")]
    [SerializeField] private bool unlocksTask;
    [InspectorName("Unlock Task Id")]
    [SerializeField] private string taskId = "npc-task";
    [InspectorName("Unlock Task Title")]
    [SerializeField] private string taskTitle = "DO THE THING";
    [InspectorName("Unlock Task Target"), Min(1)]
    [SerializeField] private int taskTarget = 1;
    [Tooltip("Task completed before showing Completed Dialogue. Usually the same as Unlock Task Id.")]
    [SerializeField] private string advanceAfterTaskId;
    [Tooltip("Optional inventory item automatically handed over when the player bumps this NPC.")]
    [SerializeField] private string requiredItemId;
    [SerializeField] private bool consumeRequiredItem = true;

    [Header("Episode Asset (Optional)")]
    [SerializeField] private string episodeNpcId;
    [Header("Optional Objective Progress")]
    [Tooltip("Progress this task when the player talks to this NPC. Leave blank for none.")]
    [SerializeField] private string progressTaskIdOnTalk;
    [Min(1), SerializeField] private int progressAmountOnTalk = 1;
    [Header("Scene UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;

    private bool inspectorQuestFinished;

    private void Awake()
    {
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
    }

    private void Start()
    {
        ResolveSceneUi();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        ResolveSceneUi();
        var npcId = string.IsNullOrWhiteSpace(episodeNpcId) ? gameObject.name : episodeNpcId;
        var usesInspectorQuest = unlocksTask;
        var hasEpisode = !usesInspectorQuest && EpisodeManager.Instance != null && EpisodeManager.Instance.HasEpisode(npcId);
        var displayedDialogue = dialogue;

        if (usesInspectorQuest)
        {
            TaskListManager.Instance?.UnlockTask(taskId, taskTitle, taskTarget);
            var taskToComplete = string.IsNullOrWhiteSpace(advanceAfterTaskId) ? taskId : advanceAfterTaskId;
            var hasRequiredItem = !string.IsNullOrWhiteSpace(requiredItemId) &&
                InventoryManager.Instance != null && InventoryManager.Instance.HasItem(requiredItemId);
            if (!inspectorQuestFinished && hasRequiredItem)
            {
                if (consumeRequiredItem) InventoryManager.Instance.RemoveItem(requiredItemId);
                TaskListManager.Instance?.CompleteTask(taskToComplete);
                inspectorQuestFinished = true;
            }
            if (inspectorQuestFinished && !string.IsNullOrWhiteSpace(completedDialogue))
                displayedDialogue = completedDialogue;
        }
        else if (hasEpisode)
        {
            displayedDialogue = EpisodeManager.Instance.TalkTo(npcId, dialogue);
        }
        if (dialogueText != null) dialogueText.text = $"{gameObject.name}: {displayedDialogue}";
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (!string.IsNullOrWhiteSpace(progressTaskIdOnTalk) && TaskListManager.Instance != null)
            TaskListManager.Instance.AddProgress(progressTaskIdOnTalk, progressAmountOnTalk);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void OnDisable()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void ResolveSceneUi()
    {
        if (dialoguePanel == null)
        {
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            foreach (var canvas in canvases)
            {
                var candidate = FindChildRecursive(canvas.transform, "Dialogue");
                if (candidate == null) continue;
                dialoguePanel = candidate.gameObject;
                break;
            }
        }
        if (dialoguePanel != null && dialogueText == null)
            dialogueText = dialoguePanel.GetComponentInChildren<TMP_Text>(true);
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name == childName) return parent;
        foreach (Transform child in parent)
        {
            var match = FindChildRecursive(child, childName);
            if (match != null) return match;
        }
        return null;
    }
}
