using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Reusable yes/no NPC quest offer with an optional item hand-in completion.</summary>
[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class QuestOfferDialogue : MonoBehaviour
{
    private static QuestOfferDialogue activeOffer;

    [Header("Quest Offer")]
    [SerializeField] private bool offersQuest = true;
    [SerializeField, TextArea] private string prompt = "NEED A QUEST?";
    [SerializeField] private string yesLabel = "YES";
    [SerializeField] private string noLabel = "NO";
    [SerializeField, TextArea] private string acceptedDialogue = "GOOD. GET TO IT.";
    [SerializeField, TextArea] private string reminderDialogue = "I'M WAITING.";
    [SerializeField, TextArea] private string completedDialogue = "EXCELLENT.";
    [SerializeField] private string taskId = "QUEST";
    [SerializeField] private string taskTitle = "DO THE THING";
    [SerializeField, TextArea(2, 3)] private string taskDescription = "";
    [Tooltip("Filename in Resources/QuestIcons without extension. Blank derives it from Task Id.")]
    [SerializeField] private string taskIconKey = "";
    [SerializeField, Min(1)] private int taskTarget = 1;
    [SerializeField] private string requiredItemId;
    [SerializeField] private bool consumeRequiredItem = true;
    [Header("Quest Reward")]
    [SerializeField] private TaskListManager.RewardKind rewardKind;
    [SerializeField, Min(0)] private int goldReward;
    [SerializeField] private string rewardItemId;
    [SerializeField] private string rewardItemName;
    [SerializeField, TextArea(2, 3)] private string rewardItemDescription;
    [SerializeField] private Sprite rewardItemIcon;

    private PlayerController player;
    private bool questAccepted;
    private bool questCompleted;
    private bool completedDialogueShown;
    private bool choosing;
    private bool showingResult;
    private bool requiresSeparation;
    private GameObject dialoguePanel;
    private TMP_Text dialogueText;
    private Button primaryButton;
    private Button secondaryButton;
    private UnityAction primaryAction;
    private UnityAction secondaryAction;

    public bool OffersQuest => offersQuest;

    private void Awake()
    {
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryBegin(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryBegin(collision);
    }

    private void TryBegin(Collision2D collision)
    {
        if (!offersQuest || requiresSeparation || activeOffer != null || !collision.gameObject.CompareTag("Player")) return;
        player = collision.gameObject.GetComponent<PlayerController>();
        if (player == null || !player.IsPlaying) return;
        if (questCompleted && completedDialogueShown)
        {
            player = null;
            return;
        }
        ResolveUi(player.PlayerSlot);
        if (dialoguePanel == null || primaryButton == null)
        {
            Debug.LogWarning($"{name} could not resolve the shared Dialogue panel or BUTTON.", this);
            player = null;
            return;
        }
        activeOffer = this;
        player.SetInputLocked(true);
        dialoguePanel.SetActive(true);

        if (questCompleted)
        {
            completedDialogueShown = true;
            ShowResult(completedDialogue);
        }
        else if (questAccepted && TryHandIn())
        {
            completedDialogueShown = true;
            ShowResult(completedDialogue);
        }
        else if (questAccepted) ShowResult(reminderDialogue);
        else ShowChoice();
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        requiresSeparation = false;
        if (player != null && collision.gameObject == player.gameObject) Close();
    }

    private void Update()
    {
        if (player == null) return;
        if (PlayerSlotInput.InventoryCancelPressed(player.PlayerSlot))
        {
            UiButtonBeep.Play();
            Close();
            return;
        }
        if (!PlayerSlotInput.AttackPressed(player.PlayerSlot)) return;
        if (choosing) Accept();
        else if (showingResult) Close();
    }

    private void ShowChoice()
    {
        choosing = true;
        showingResult = false;
        SetText(prompt);
        SetButton(primaryButton, yesLabel);
        primaryAction = Accept;
        primaryButton.onClick.AddListener(primaryAction);
        primaryButton.gameObject.SetActive(true);
        if (secondaryButton == null)
        {
            secondaryButton = Instantiate(primaryButton, primaryButton.transform.parent);
            secondaryButton.name = "Quest Offer No";
            if (secondaryButton.transform is RectTransform rect) rect.anchoredPosition += new Vector2(150f, 0f);
        }
        SetButton(secondaryButton, noLabel);
        secondaryAction = Decline;
        secondaryButton.onClick.AddListener(secondaryAction);
        secondaryButton.gameObject.SetActive(true);
    }

    private void Accept()
    {
        if (!choosing) return;
        UiButtonBeep.Play();
        questAccepted = true;
        TaskListManager.Instance?.UnlockTask(taskId, taskTitle, taskTarget, taskDescription, taskIconKey,
            rewardKind, goldReward, rewardItemId, rewardItemName, rewardItemDescription, rewardItemIcon);
        ShowResult(acceptedDialogue);
    }

    private void Decline()
    {
        if (!choosing) return;
        UiButtonBeep.Play();
        ShowResult("NOT A CHANGE.");
    }

    private bool TryHandIn()
    {
        if (string.IsNullOrWhiteSpace(requiredItemId)) return false;
        var inventory = player != null ? player.Inventory : null;
        if (inventory == null || !inventory.HasItem(requiredItemId)) return false;
        if (consumeRequiredItem) inventory.RemoveItem(requiredItemId);
        TaskListManager.Instance?.TurnInTask(taskId, player);
        questCompleted = true;
        return true;
    }

    private void ShowResult(string text)
    {
        choosing = false;
        showingResult = true;
        RemoveButtonListeners();
        if (secondaryButton != null) secondaryButton.gameObject.SetActive(false);
        SetText(text);
        SetButton(primaryButton, "CONTINUE");
        primaryAction = Close;
        primaryButton.onClick.AddListener(primaryAction);
        primaryButton.gameObject.SetActive(true);
    }

    private void Close()
    {
        if (player != null) requiresSeparation = true;
        RemoveButtonListeners();
        if (primaryButton != null) primaryButton.gameObject.SetActive(false);
        if (secondaryButton != null) secondaryButton.gameObject.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        player?.SetInputLocked(false);
        player = null;
        choosing = showingResult = false;
        if (activeOffer == this) activeOffer = null;
    }

    private void OnDisable()
    {
        if (activeOffer == this) Close();
    }

    private void ResolveUi(int playerSlot = 0)
    {
        var desiredPanel = DialogueUiRegistry.ResolvePanel(playerSlot == 0 ? 1 : playerSlot);
        if (desiredPanel != dialoguePanel)
        {
            dialoguePanel = desiredPanel;
            dialogueText = null;
            primaryButton = null;
            secondaryButton = null;
        }
        if (dialoguePanel == null)
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                var found = FindChild(canvas.transform, "Dialogue");
                if (found == null) continue;
                dialoguePanel = found.gameObject;
                break;
            }
        if (dialoguePanel == null) return;
        if (dialogueText == null)
        {
            var found = FindChild(dialoguePanel.transform, "Dialogue Text");
            dialogueText = found != null ? found.GetComponent<TMP_Text>() : null;
        }
        if (primaryButton == null)
        {
            var found = FindChild(dialoguePanel.transform, "BUTTON");
            primaryButton = found != null ? found.GetComponent<Button>() : null;
            // The authored dialogue UI currently calls this control AdvanceButton.
            // Prefer BUTTON when present, but any child Button is a valid shared
            // advance control and keeps quest offers independent of its exact name.
            if (primaryButton == null)
                primaryButton = dialoguePanel.GetComponentInChildren<Button>(true);
        }
    }

    private void SetText(string text)
    {
        if (dialogueText != null) dialogueText.text = $"{name.ToUpperInvariant()}: {text}";
    }

    private void RemoveButtonListeners()
    {
        if (primaryAction != null && primaryButton != null) primaryButton.onClick.RemoveListener(primaryAction);
        if (secondaryAction != null && secondaryButton != null) secondaryButton.onClick.RemoveListener(secondaryAction);
        primaryAction = null;
        secondaryAction = null;
    }

    private static void SetButton(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        if (parent.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var found = FindChild(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}
