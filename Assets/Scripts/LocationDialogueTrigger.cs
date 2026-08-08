using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class LocationDialogueTrigger : MonoBehaviour
{
    private static LocationDialogueTrigger active;

    [Tooltip("Character who speaks this location dialogue.")]
    [SerializeField] private PlayerCharacter speaker = PlayerCharacter.Bronch;
    [TextArea(2, 4), SerializeField] private string sentence = "I REMEMBER THIS PLACE.";
    [SerializeField] private bool playOnce = true;

    private bool fired;
    private GameObject dialoguePanel;
    private TMP_Text dialogueText;
    private Button closeButton;
    private UnityAction closeAction;
    private readonly List<PlayerController> lockedPlayers = new();

    public static void ShowLocationEntry(
        string message,
        PlayerCharacter speaker = PlayerCharacter.Bronch)
    {
        if (active != null) return;
        var controller = FindObjectsByType<LocationDialogueTrigger>(FindObjectsInactive.Include)
            .FirstOrDefault(candidate => candidate != null && candidate.gameObject.activeInHierarchy);
        if (controller == null)
        {
            var runtimeController = new GameObject("Location Dialogue Controller");
            controller = runtimeController.AddComponent<LocationDialogueTrigger>();
        }
        controller.Show(message, speaker, true);
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (active != null || (playOnce && fired) || !other.CompareTag("Player")) return;
        var player = other.GetComponent<PlayerController>();
        if (player == null || !player.IsPlaying) return;
        fired = true;
        Show(sentence, speaker, true, player.PlayerSlot);
    }

    private void Update()
    {
        if (active != this) return;
        foreach (var player in PlayerController.Instances)
        {
            if (player != null && player.IsPlaying &&
                (PlayerSlotInput.AttackPressed(player.PlayerSlot) || PlayerSlotInput.InventoryCancelPressed(player.PlayerSlot)))
            {
                UiButtonBeep.Play();
                Close();
                return;
            }
        }
    }

    private void Show(string message, PlayerCharacter speakingCharacter, bool lockPlayers, int playerSlot = 1)
    {
        ResolveUi(playerSlot);
        if (dialoguePanel == null) return;
        active = this;
        dialoguePanel.SetActive(true);
        if (dialogueText != null)
        {
            var speakerName = speakingCharacter == PlayerCharacter.Pip ? "PIP" : "BRONCH";
            dialogueText.text = $"{speakerName}: {message}";
        }
        if (lockPlayers)
            foreach (var player in PlayerController.Instances)
                if (player != null && player.IsPlaying)
                {
                    player.SetInputLocked(true);
                    lockedPlayers.Add(player);
                }
        if (closeButton != null)
        {
            closeAction = Close;
            closeButton.onClick.AddListener(closeAction);
            closeButton.gameObject.SetActive(true);
        }
    }

    private void Close()
    {
        if (active != this) return;
        if (closeAction != null && closeButton != null) closeButton.onClick.RemoveListener(closeAction);
        closeAction = null;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        foreach (var player in lockedPlayers) player?.SetInputLocked(false);
        lockedPlayers.Clear();
        active = null;
    }

    private void OnDisable()
    {
        if (active == this) Close();
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        var previous = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(box.offset, box.size);
        Gizmos.matrix = previous;
    }

    private void ResolveUi(int playerSlot = 1)
    {
        var desiredPanel = DialogueUiRegistry.ResolvePanel(playerSlot);
        if (desiredPanel != dialoguePanel)
        {
            dialoguePanel = desiredPanel;
            dialogueText = null;
            closeButton = null;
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
        var text = FindChild(dialoguePanel.transform, "Dialogue Text");
        dialogueText = text != null ? text.GetComponent<TMP_Text>() : null;
        var button = FindChild(dialoguePanel.transform, "BUTTON");
        closeButton = button != null
            ? button.GetComponent<Button>()
            : dialoguePanel.GetComponentInChildren<Button>(true);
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
