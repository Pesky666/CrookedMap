using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Reusable NPC interaction that sells an inventory item, optionally configured with a use reward.</summary>
[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class ItemPurchaseRedeemDialogue : MonoBehaviour
{
    private static ItemPurchaseRedeemDialogue active;

    [Header("Sale")]
    [SerializeField, Min(0)] private int price = 1;
    [SerializeField] private string purchasedItemId = "LOTTERY_TICKET";
    [SerializeField] private string purchasedItemName = "LOTTERY TICKET";
    [SerializeField] private Sprite purchasedItemIcon;
    [Header("Character Purchase Dialogue")]
    [SerializeField, TextArea] private string pipPurchasePrompt = "ONE GROAT FOR A TICKET?";
    [SerializeField, TextArea] private string bramblePurchasePrompt = "ONE GROAT FOR A TICKET?";
    [SerializeField, TextArea] private string pipPurchaseSuccess = "GOOD LUCK.";
    [SerializeField, TextArea] private string bramblePurchaseSuccess = "GOOD LUCK.";
    [Header("Purchase Settings")]
    [SerializeField, TextArea] private string insufficientGold = "NO GROAT, NO TICKET.";
    [SerializeField] private string buyLabel = "BUY";
    [SerializeField] private string declineLabel = "NO";
    [Header("Redemption")]
    [SerializeField] private string rewardItemId = "RAT_RING";
    [SerializeField] private string rewardItemName = "RAT RING";
    [SerializeField, TextArea] private string rewardDescription = "THE RATS SEEM TO LIKE IT.";
    [SerializeField] private Sprite rewardItemIcon;
    [SerializeField, TextArea] private string alreadyRewardedDialogue = "YOU ALREADY HAVE A RAT RING.";

    private PlayerController player;
    private GameObject panel;
    private TMP_Text dialogueText;
    private Button primaryButton;
    private Button secondaryButton;
    private UnityAction primaryAction;
    private UnityAction secondaryAction;
    private bool choosing;
    private bool showingResult;
    private bool requiresSeparation;
    private bool buySelected = true;

    public bool IsActive => enabled;

    private void Awake()
    {
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = false;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryBegin(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryBegin(collision);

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
        if (choosing)
        {
            if (PlayerSlotInput.InventoryLeftPressed(player.PlayerSlot)) SelectChoice(true);
            if (PlayerSlotInput.InventoryRightPressed(player.PlayerSlot)) SelectChoice(false);
        }
        if (!PlayerSlotInput.AttackPressed(player.PlayerSlot)) return;
        if (choosing)
        {
            if (buySelected) Buy(); else Decline();
        }
        else if (showingResult) Close();
    }

    private void TryBegin(Collision2D collision)
    {
        if (requiresSeparation || active != null || !collision.gameObject.CompareTag("Player")) return;
        var candidate = collision.gameObject.GetComponent<PlayerController>();
        if (candidate == null || !candidate.IsPlaying) return;
        // Resolve against the colliding Player before assigning the active dialogue
        // owner. On a fresh interaction `player` is intentionally still null here.
        ResolveUi(candidate.PlayerSlot);
        if (panel == null || primaryButton == null)
        {
            Debug.LogWarning($"{name} could not resolve the shared Dialogue panel or its Button.", this);
            return;
        }
        player = candidate;
        active = this;
        player.SetInputLocked(true);
        panel.SetActive(true);
        var inventory = player.Inventory;
        if (inventory.HasItem(purchasedItemId)) ShowResult("USE THE TICKET IN YOUR ITEMS.");
        else if (inventory.HasItem(rewardItemId)) ShowResult(alreadyRewardedDialogue);
        else ShowChoice();
    }

    private void ShowChoice()
    {
        choosing = true;
        buySelected = true;
        SetText(CharacterText(pipPurchasePrompt, bramblePurchasePrompt));
        ConfigureButton(primaryButton, buyLabel, Buy);
        if (secondaryButton == null)
        {
            secondaryButton = Instantiate(primaryButton, primaryButton.transform.parent);
            secondaryButton.name = "Purchase Decline";
            ((RectTransform)secondaryButton.transform).anchoredPosition += new Vector2(150f, 0f);
        }
        ConfigureButton(secondaryButton, declineLabel, Decline);
        RefreshChoiceLabels();
    }

    private void SelectChoice(bool selectBuy)
    {
        if (buySelected == selectBuy) return;
        UiButtonBeep.Play();
        buySelected = selectBuy;
        RefreshChoiceLabels();
    }

    private void RefreshChoiceLabels()
    {
        SetButtonLabel(primaryButton, buySelected ? $"> {buyLabel} <" : buyLabel);
        SetButtonLabel(secondaryButton, buySelected ? declineLabel : $"> {declineLabel} <");
    }

    private void Buy()
    {
        if (!choosing) return;
        UiButtonBeep.Play();
        if (!player.SpendGold(price)) { ShowResult(insufficientGold); return; }
        purchasedItemIcon ??= Resources.Load<Sprite>("InventoryIcons/LotteryTicket") ??
                              Resources.Load<Sprite>("Inventory/LotteryTicket") ??
                              Resources.Load<Sprite>("Sprites/LotteryTicket");
        rewardItemIcon ??= Resources.Load<Sprite>("InventoryIcons/RatRing") ??
                           Resources.Load<Sprite>("Inventory/RatRing") ??
                           Resources.Load<Sprite>("Sprites/RatRing");
        player.Inventory.AddItem(purchasedItemId, purchasedItemName, "A CHANCE AT SOMETHING STRANGE.", purchasedItemIcon,
            useEffect: InventoryManager.UseEffect.GrantItem,
            rewardId: rewardItemId,
            rewardName: rewardItemName,
            rewardDescription: rewardDescription,
            rewardIcon: rewardItemIcon);
        ShowResult(CharacterText(pipPurchaseSuccess, bramblePurchaseSuccess));
    }

    private void Decline()
    {
        UiButtonBeep.Play();
        ShowResult("NOT A CHANGE.");
    }

    private void ShowResult(string message)
    {
        choosing = false;
        showingResult = true;
        RemoveListeners();
        if (secondaryButton != null) secondaryButton.gameObject.SetActive(false);
        SetText(message);
        ConfigureButton(primaryButton, "CONTINUE", Close);
    }

    private void Close()
    {
        if (player != null) requiresSeparation = true;
        RemoveListeners();
        if (primaryButton != null) primaryButton.gameObject.SetActive(false);
        if (secondaryButton != null) secondaryButton.gameObject.SetActive(false);
        if (panel != null) panel.SetActive(false);
        player?.SetInputLocked(false);
        player = null;
        choosing = showingResult = false;
        if (active == this) active = null;
    }

    private void OnDisable() { if (active == this) Close(); }

    private void ResolveUi(int playerSlot = 0)
    {
        var desiredPanel = DialogueUiRegistry.ResolvePanel(playerSlot == 0 ? 1 : playerSlot);
        if (desiredPanel != panel)
        {
            panel = desiredPanel;
            dialogueText = null;
            primaryButton = null;
        }
        if (panel == null)
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                var found = FindChild(canvas.transform, "Dialogue");
                if (found == null) continue;
                panel = found.gameObject;
                break;
            }
        if (panel == null) return;
        if (dialogueText == null)
        {
            var found = FindChild(panel.transform, "Dialogue Text");
            dialogueText = found != null ? found.GetComponent<TMP_Text>() : panel.GetComponentInChildren<TMP_Text>(true);
        }
        if (primaryButton == null)
        {
            var found = FindChild(panel.transform, "BUTTON");
            primaryButton = found != null ? found.GetComponent<Button>() : panel.GetComponentInChildren<Button>(true);
        }
    }

    private void ConfigureButton(Button button, string label, UnityAction action)
    {
        if (button == null) return;
        SetButtonLabel(button, label);
        button.onClick.AddListener(action);
        if (button == primaryButton) primaryAction = action; else secondaryAction = action;
        button.gameObject.SetActive(true);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null) return;
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
    }

    private void RemoveListeners()
    {
        if (primaryButton != null && primaryAction != null) primaryButton.onClick.RemoveListener(primaryAction);
        if (secondaryButton != null && secondaryAction != null) secondaryButton.onClick.RemoveListener(secondaryAction);
        primaryAction = secondaryAction = null;
    }

    private void SetText(string value) { if (dialogueText != null) dialogueText.text = $"{name.ToUpperInvariant()}: {value}"; }

    private string CharacterText(string pipText, string brambleText)
    {
        return player != null && player.Character == PlayerCharacter.Pip ? pipText : brambleText;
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
