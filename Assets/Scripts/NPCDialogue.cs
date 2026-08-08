using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class NPCDialogue : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField, TextArea(2, 4)]
    private string dialogue = "HELLO. I AM EXTREMELY BUSY STANDING HERE.";
    [SerializeField, TextArea(2, 4)]
    private string completedDialogue = "THANK YOU. I WILL TREASURE THIS UNTIL I LOSE IT AGAIN.";
    [Tooltip("Ordered lines for the default conversation. Leave empty to use Dialogue as a single NPC line.")]
    [SerializeField] private List<EpisodeDefinition.ConversationLine> conversation = new();
    [Tooltip("Ordered lines after the Inspector Quest is finished. Leave empty to use Completed Dialogue.")]
    [SerializeField] private List<EpisodeDefinition.ConversationLine> completedConversation = new();

    [Header("Inspector Quest (Overrides Episode)")]
    [SerializeField] private bool unlocksTask;
    [InspectorName("Unlock Task Id")]
    [SerializeField] private string taskId = "npc-task";
    [InspectorName("Unlock Task Title")]
    [SerializeField] private string taskTitle = "DO THE THING";
    [InspectorName("Quest Description"), TextArea(2, 3)]
    [SerializeField] private string taskDescription = "";
    [InspectorName("Quest Icon Key")]
    [SerializeField] private string taskIconKey = "";
    [InspectorName("Unlock Task Target"), Min(1)]
    [SerializeField] private int taskTarget = 1;
    [Tooltip("Task completed before showing Completed Dialogue. Usually the same as Unlock Task Id.")]
    [SerializeField] private string advanceAfterTaskId;
    [Tooltip("Optional inventory item automatically handed over when the player bumps this NPC.")]
    [SerializeField] private string requiredItemId;
    [SerializeField] private bool consumeRequiredItem = true;
    [Tooltip("When disabled, the quest-completion acknowledgement is shown once, then this NPC is silent.")]
    [SerializeField] private bool repeatCompletedDialogue;
    [Header("Inspector Quest Reward")]
    [SerializeField] private TaskListManager.RewardKind rewardKind;
    [SerializeField, Min(0)] private int goldReward;
    [SerializeField] private string rewardItemId;
    [SerializeField] private string rewardItemName;
    [SerializeField, TextArea(2, 3)] private string rewardItemDescription;
    [SerializeField] private Sprite rewardItemIcon;

    [Header("Episode Asset (Optional)")]
    [SerializeField] private string episodeNpcId;
    [Header("Optional Objective Progress")]
    [Tooltip("Progress this task when the player talks to this NPC. Leave blank for none.")]
    [SerializeField] private string progressTaskIdOnTalk;
    [Min(1), SerializeField] private int progressAmountOnTalk = 1;
    [Header("Scene UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [Tooltip("Advance prompt/control. Automatically finds a Dialogue child named BUTTON.")]
    [SerializeField] private GameObject advanceButton;

    private bool inspectorQuestFinished;
    private bool completedDialogueShown;
    private IReadOnlyList<EpisodeDefinition.ConversationLine> activeConversation;
    private int activeLineIndex;
    private GameObject currentPlayer;
    private PlayerController currentPlayerController;
    private bool conversationOpen;
    private Button advanceUiButton;
    private int lastAdvanceFrame = -1;

    private void Awake()
    {
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
        ResolveSceneUi();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void Start()
    {
        ResolveSceneUi();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    private void Update()
    {
        if (!conversationOpen || currentPlayerController == null) return;
        if (PlayerSlotInput.InventoryCancelPressed(currentPlayerController.PlayerSlot))
        {
            UiButtonBeep.Play();
            CloseConversation();
            return;
        }
        if (!AdvancePressed()) return;
        AdvanceConversation();
    }

    private void AdvanceConversation()
    {
        if (!conversationOpen || lastAdvanceFrame == Time.frameCount) return;
        UiButtonBeep.Play();
        lastAdvanceFrame = Time.frameCount;
        activeLineIndex++;
        if (activeConversation != null && activeLineIndex < activeConversation.Count)
        {
            DisplayActiveLine();
            return;
        }
        CloseConversation();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        if (GetComponent<ArmWrestleOpponent>()?.ArmWrestles == true) return;
        if (GetComponent<TankardShuffleOpponent>()?.OffersTankardShuffle == true) return;
        if (GetComponent<QuestOfferDialogue>()?.OffersQuest == true) return;
        if (GetComponent<ItemPurchaseRedeemDialogue>()?.IsActive == true) return;
        var playerController = collision.gameObject.GetComponent<PlayerController>();
        if (playerController == null || !playerController.IsPlaying) return;
        var playerInventory = collision.gameObject.GetComponent<InventoryManager>();
        ResolveSceneUi(playerController.PlayerSlot);
        var npcId = string.IsNullOrWhiteSpace(episodeNpcId) ? gameObject.name : episodeNpcId;
        var usesInspectorQuest = unlocksTask;
        var hasEpisode = !usesInspectorQuest && EpisodeManager.Instance != null && EpisodeManager.Instance.HasEpisode(npcId);
        IReadOnlyList<EpisodeDefinition.ConversationLine> displayedConversation =
            SelectConversation(conversation, dialogue);

        if (usesInspectorQuest)
        {
            TaskListManager.Instance?.UnlockTask(taskId, taskTitle, taskTarget, taskDescription, taskIconKey,
                rewardKind, goldReward, rewardItemId, rewardItemName, rewardItemDescription, rewardItemIcon);
            var taskToComplete = string.IsNullOrWhiteSpace(advanceAfterTaskId) ? taskId : advanceAfterTaskId;
            var hasRequiredItem = !string.IsNullOrWhiteSpace(requiredItemId) &&
                playerInventory != null && playerInventory.HasItem(requiredItemId);
            if (!inspectorQuestFinished && hasRequiredItem)
            {
                if (consumeRequiredItem) playerInventory.RemoveItem(requiredItemId);
                TaskListManager.Instance?.TurnInTask(taskToComplete, playerController);
                inspectorQuestFinished = true;
            }
            if (inspectorQuestFinished)
            {
                if (completedDialogueShown && !repeatCompletedDialogue) return;
                displayedConversation = SelectConversation(completedConversation, completedDialogue);
                completedDialogueShown = true;
            }
        }
        else if (hasEpisode)
        {
            displayedConversation = EpisodeManager.Instance.TalkTo(npcId, dialogue, playerInventory);
        }
        BeginConversation(displayedConversation, collision.gameObject, playerController);
        if (!string.IsNullOrWhiteSpace(progressTaskIdOnTalk) && TaskListManager.Instance != null)
            TaskListManager.Instance.AddProgress(progressTaskIdOnTalk, progressAmountOnTalk, playerController);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        CloseConversation();
    }

    private void OnDisable()
    {
        CloseConversation();
    }

    private void BeginConversation(
        IReadOnlyList<EpisodeDefinition.ConversationLine> lines,
        GameObject player,
        PlayerController playerController)
    {
        activeConversation = lines;
        activeLineIndex = 0;
        currentPlayer = player;
        currentPlayerController = playerController;
        conversationOpen = activeConversation != null && activeConversation.Count > 0;
        if (!conversationOpen) return;
        currentPlayerController?.SetInputLocked(true);
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (advanceButton != null) advanceButton.SetActive(true);
        DisplayActiveLine();
    }

    private void DisplayActiveLine()
    {
        if (dialogueText == null || activeConversation == null || activeLineIndex >= activeConversation.Count) return;
        var line = activeConversation[activeLineIndex];
        var speaker = line.speaker == EpisodeDefinition.Speaker.Player && currentPlayer != null
            ? currentPlayer.name
            : gameObject.name;
        var character = currentPlayerController != null
            ? currentPlayerController.Character
            : PlayerCharacter.Bronch;
        dialogueText.text = $"{speaker}: {line.ResolveText(character)}";
    }

    private void CloseConversation()
    {
        if (!conversationOpen && activeConversation == null) return;
        conversationOpen = false;
        activeConversation = null;
        currentPlayer = null;
        var playerToUnlock = currentPlayerController;
        currentPlayerController = null;
        if (advanceButton != null) advanceButton.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        playerToUnlock?.SetInputLocked(false);
    }

    private static IReadOnlyList<EpisodeDefinition.ConversationLine> SelectConversation(
        List<EpisodeDefinition.ConversationLine> lines,
        string fallback)
    {
        if (lines != null && lines.Count > 0) return lines;
        return new[]
        {
            new EpisodeDefinition.ConversationLine
            {
                speaker = EpisodeDefinition.Speaker.Npc,
                text = fallback
            }
        };
    }

    private void ResolveSceneUi(int playerSlot = 0)
    {
        var desiredPanel = DialogueUiRegistry.ResolvePanel(playerSlot == 0 ? 1 : playerSlot);
        if (desiredPanel != dialoguePanel)
        {
            dialoguePanel = desiredPanel;
            dialogueText = null;
            advanceButton = null;
            advanceUiButton = null;
        }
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
        if (dialoguePanel != null && advanceButton == null)
        {
            var candidate = FindChildRecursive(dialoguePanel.transform, "BUTTON");
            if (candidate != null)
                advanceButton = candidate.gameObject;
            else
            {
                var button = dialoguePanel.GetComponentInChildren<Button>(true);
                if (button != null) advanceButton = button.gameObject;
            }
        }
        if (dialoguePanel != null && dialogueText == null)
        {
            var namedText = FindChildRecursive(dialoguePanel.transform, "Dialogue Text");
            if (namedText != null) dialogueText = namedText.GetComponent<TMP_Text>();
            if (dialogueText == null)
            {
                foreach (var candidate in dialoguePanel.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (advanceButton != null && candidate.transform.IsChildOf(advanceButton.transform)) continue;
                    dialogueText = candidate;
                    break;
                }
            }
        }
        if (advanceButton != null && advanceUiButton == null)
        {
            advanceUiButton = advanceButton.GetComponent<Button>();
            if (advanceUiButton != null) advanceUiButton.onClick.AddListener(AdvanceConversation);
        }
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var match = FindChildRecursive(child, childName);
            if (match != null) return match;
        }
        return null;
    }

    private bool AdvancePressed()
    {
        return currentPlayerController != null &&
            PlayerSlotInput.AttackPressed(currentPlayerController.PlayerSlot);
    }
}
