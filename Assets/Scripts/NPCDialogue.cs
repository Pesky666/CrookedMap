using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[System.Serializable]
public sealed class DialogueLine
{
    public enum Speaker
    {
        Npc,
        Player
    }

    public Speaker speaker = Speaker.Npc;
    [TextArea(2, 5)] public string text;
    [Tooltip("Optional line used when Bronch is the active player.")]
    [TextArea(2, 5)] public string bronchText;
    [Tooltip("Optional line used when Pip is the active player.")]
    [TextArea(2, 5)] public string pipText;

    public string ResolveText(PlayerCharacter character)
    {
        var variant = character == PlayerCharacter.Bronch ? bronchText : pipText;
        return string.IsNullOrWhiteSpace(variant) ? text : variant;
    }
}

/// <summary>Runtime quest configuration supplied by an episode data file.</summary>
public sealed class NpcEpisodeQuestConfig
{
    public string Id;
    public string Title;
    public string Description;
    public string IconKey;
    public int Target = 1;
    public string RequiredItemId;
    public bool ConsumeRequiredItem = true;
    public bool RequireAcceptance;
    public string AcceptLabel = "YES";
    public string RefuseLabel = "NO";
    public string AcceptedDialogue = "GOOD. GET TO IT.";
    public string RefusedDialogue = "VERY WELL.";
    public string ReminderDialogue = "I'M WAITING.";
    public TaskListManager.RewardKind RewardKind;
    public int GoldReward;
    public string RewardItemId;
    public string RewardItemName;
    public string RewardItemDescription;
    public Sprite RewardItemIcon;
}

[RequireComponent(typeof(Rigidbody2D))]
public sealed class NPCDialogue : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField, TextArea(2, 4)]
    private string dialogue = "HELLO. I AM EXTREMELY BUSY STANDING HERE.";
    [SerializeField, TextArea(2, 4)]
    private string completedDialogue = "THANK YOU. I WILL TREASURE THIS UNTIL I LOSE IT AGAIN.";
    [Tooltip("Ordered lines for the default conversation. Leave empty to use Dialogue as a single NPC line.")]
    [SerializeField] private List<DialogueLine> conversation = new();
    [Tooltip("Ordered lines after the Inspector Quest is finished. Leave empty to use Completed Dialogue.")]
    [SerializeField] private List<DialogueLine> completedConversation = new();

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
    [Header("Quest Acceptance (Optional)")]
    [Tooltip("After the opening conversation, ask the player to accept or refuse this quest.")]
    [SerializeField] private bool requireAcceptance;
    [SerializeField] private string acceptLabel = "YES";
    [SerializeField] private string refuseLabel = "NO";
    [SerializeField, TextArea(2, 3)] private string acceptedDialogue = "GOOD. GET TO IT.";
    [SerializeField, TextArea(2, 3)] private string refusedDialogue = "VERY WELL.";
    [SerializeField, TextArea(2, 3)] private string reminderDialogue = "I'M WAITING.";
    [Header("Inspector Quest Reward")]
    [SerializeField] private TaskListManager.RewardKind rewardKind;
    [SerializeField, Min(0)] private int goldReward;
    [SerializeField] private string rewardItemId;
    [SerializeField] private string rewardItemName;
    [SerializeField, TextArea(2, 3)] private string rewardItemDescription;
    [SerializeField] private Sprite rewardItemIcon;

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
    private IReadOnlyList<DialogueLine> activeConversation;
    private int activeLineIndex;
    private GameObject currentPlayer;
    private PlayerController currentPlayerController;
    private bool conversationOpen;
    private Button advanceUiButton;
    private Button refuseUiButton;
    private UnityAction acceptAction;
    private UnityAction refuseAction;
    private bool questAccepted;
    private bool choosingQuest;
    private bool showChoiceAfterConversation;
    private bool unlockAfterConversation;
    private int lastAdvanceFrame = -1;

    /// <summary>
    /// Makes episode JSON authoritative for this NPC. Called before Start by the
    /// generic episode loader; scene Inspector text remains an emergency fallback.
    /// </summary>
    public void ApplyEpisodeContent(
        IReadOnlyList<DialogueLine> defaultLines,
        IReadOnlyList<DialogueLine> completionLines,
        NpcEpisodeQuestConfig quest)
    {
        conversation = defaultLines != null ? new List<DialogueLine>(defaultLines) : new List<DialogueLine>();
        completedConversation = completionLines != null
            ? new List<DialogueLine>(completionLines)
            : new List<DialogueLine>();

        unlocksTask = quest != null;
        if (quest == null)
        {
            taskId = string.Empty;
            advanceAfterTaskId = string.Empty;
            requiredItemId = string.Empty;
            requireAcceptance = false;
            rewardKind = TaskListManager.RewardKind.None;
            goldReward = 0;
            rewardItemId = string.Empty;
            return;
        }

        taskId = quest.Id;
        taskTitle = quest.Title;
        taskDescription = quest.Description;
        taskIconKey = quest.IconKey;
        taskTarget = Mathf.Max(1, quest.Target);
        advanceAfterTaskId = quest.Id;
        requiredItemId = quest.RequiredItemId;
        consumeRequiredItem = quest.ConsumeRequiredItem;
        requireAcceptance = quest.RequireAcceptance;
        acceptLabel = string.IsNullOrWhiteSpace(quest.AcceptLabel) ? "YES" : quest.AcceptLabel;
        refuseLabel = string.IsNullOrWhiteSpace(quest.RefuseLabel) ? "NO" : quest.RefuseLabel;
        acceptedDialogue = quest.AcceptedDialogue;
        refusedDialogue = quest.RefusedDialogue;
        reminderDialogue = quest.ReminderDialogue;
        rewardKind = quest.RewardKind;
        goldReward = quest.GoldReward;
        rewardItemId = quest.RewardItemId;
        rewardItemName = quest.RewardItemName;
        rewardItemDescription = quest.RewardItemDescription;
        rewardItemIcon = quest.RewardItemIcon;
    }

    private void Awake()
    {
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.freezeRotation = true;
        // NPCs can use any authored solid 2D collider. This lets the inactive
        // player use their existing CircleCollider2D for solo-player dialogue,
        // while ordinary NPCs may still use a BoxCollider2D.
        foreach (var collider in GetComponents<Collider2D>())
            collider.isTrigger = false;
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
        if (choosingQuest) { AcceptQuest(); return; }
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
        if (showChoiceAfterConversation)
        {
            ShowQuestChoice();
            return;
        }
        if (unlockAfterConversation) UnlockInspectorQuest();
        CloseConversation();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        if (GetComponent<ArmWrestleOpponent>()?.ArmWrestles == true) return;
        if (GetComponent<TankardShuffleOpponent>()?.OffersTankardShuffle == true) return;
        if (GetComponent<ItemPurchaseRedeemDialogue>()?.IsActive == true) return;
        var playerController = collision.gameObject.GetComponent<PlayerController>();
        if (playerController == null || !playerController.IsPlaying) return;
        var playerInventory = collision.gameObject.GetComponent<InventoryManager>();
        ResolveSceneUi(playerController.PlayerSlot);
        var usesInspectorQuest = unlocksTask;
        IReadOnlyList<DialogueLine> displayedConversation =
            SelectConversation(conversation, dialogue);

        if (usesInspectorQuest)
        {
            var taskToComplete = string.IsNullOrWhiteSpace(advanceAfterTaskId) ? taskId : advanceAfterTaskId;
            var hasRequiredItem = !string.IsNullOrWhiteSpace(requiredItemId) &&
                playerInventory != null && playerInventory.HasItem(requiredItemId);
            if (questAccepted && !inspectorQuestFinished && hasRequiredItem)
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
            else if (questAccepted)
            {
                displayedConversation = SelectConversation(null, reminderDialogue);
            }
        }
        BeginConversation(displayedConversation, collision.gameObject, playerController);
        showChoiceAfterConversation = usesInspectorQuest && !questAccepted && requireAcceptance;
        unlockAfterConversation = usesInspectorQuest && !questAccepted && !requireAcceptance;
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
        IReadOnlyList<DialogueLine> lines,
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

    private void ShowQuestChoice()
    {
        showChoiceAfterConversation = false;
        choosingQuest = true;
        activeConversation = null;
        if (advanceUiButton == null) return;
        advanceUiButton.onClick.RemoveListener(AdvanceConversation);
        SetButtonLabel(advanceUiButton, acceptLabel);
        acceptAction = AcceptQuest;
        advanceUiButton.onClick.AddListener(acceptAction);
        if (refuseUiButton == null)
        {
            refuseUiButton = Instantiate(advanceUiButton, advanceUiButton.transform.parent);
            refuseUiButton.name = "Quest Refuse";
            refuseUiButton.onClick.RemoveAllListeners();
            if (refuseUiButton.transform is RectTransform rect) rect.anchoredPosition += new Vector2(150f, 0f);
        }
        SetButtonLabel(refuseUiButton, refuseLabel);
        refuseAction = RefuseQuest;
        refuseUiButton.onClick.AddListener(refuseAction);
        refuseUiButton.gameObject.SetActive(true);
    }

    private void AcceptQuest()
    {
        if (!choosingQuest) return;
        UiButtonBeep.Play();
        questAccepted = true;
        UnlockInspectorQuest();
        ShowChoiceResult(acceptedDialogue);
    }

    private void RefuseQuest()
    {
        if (!choosingQuest) return;
        UiButtonBeep.Play();
        ShowChoiceResult(refusedDialogue);
    }

    private void ShowChoiceResult(string text)
    {
        choosingQuest = false;
        RemoveChoiceListeners();
        if (refuseUiButton != null) refuseUiButton.gameObject.SetActive(false);
        activeConversation = SelectConversation(null, text);
        activeLineIndex = 0;
        SetButtonLabel(advanceUiButton, "CONTINUE");
        advanceUiButton.onClick.AddListener(AdvanceConversation);
        DisplayActiveLine();
    }

    private void UnlockInspectorQuest()
    {
        unlockAfterConversation = false;
        questAccepted = true;
        TaskListManager.Instance?.UnlockTask(taskId, taskTitle, taskTarget, taskDescription, taskIconKey,
            rewardKind, goldReward, rewardItemId, rewardItemName, rewardItemDescription, rewardItemIcon);
    }

    private void DisplayActiveLine()
    {
        if (dialogueText == null || activeConversation == null || activeLineIndex >= activeConversation.Count) return;
        var line = activeConversation[activeLineIndex];
        var speaker = line.speaker == DialogueLine.Speaker.Player && currentPlayer != null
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
        showChoiceAfterConversation = false;
        unlockAfterConversation = false;
        choosingQuest = false;
        RemoveChoiceListeners();
        if (refuseUiButton != null) refuseUiButton.gameObject.SetActive(false);
        if (advanceUiButton != null)
        {
            advanceUiButton.onClick.RemoveListener(AdvanceConversation);
            advanceUiButton.onClick.AddListener(AdvanceConversation);
        }
        activeConversation = null;
        currentPlayer = null;
        var playerToUnlock = currentPlayerController;
        currentPlayerController = null;
        if (advanceButton != null) advanceButton.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        playerToUnlock?.SetInputLocked(false);
    }

    private static IReadOnlyList<DialogueLine> SelectConversation(
        List<DialogueLine> lines,
        string fallback)
    {
        if (lines != null && lines.Count > 0) return lines;
        return new[]
        {
            new DialogueLine
            {
                speaker = DialogueLine.Speaker.Npc,
                text = fallback
            }
        };
    }

    private void RemoveChoiceListeners()
    {
        if (advanceUiButton != null && acceptAction != null) advanceUiButton.onClick.RemoveListener(acceptAction);
        if (refuseUiButton != null && refuseAction != null) refuseUiButton.onClick.RemoveListener(refuseAction);
        acceptAction = null;
        refuseAction = null;
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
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
