using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections.Generic;

[RequireComponent(typeof(Collider2D))]
public sealed class ArmWrestleOpponent : MonoBehaviour
{
    private static ArmWrestleOpponent activeContest;
    private static readonly Dictionary<PlayerController, int> boutsPlayed = new();
    private const int MaximumBoutsPerPlayer = 3;

    [Header("Arm Wrestle")]
    [SerializeField] private bool armWrestles = true;
    [SerializeField, Min(1)] private int stake = 1;
    [SerializeField, Min(0.1f)] private float startingStrength = 1f;
    [SerializeField, Min(0.01f)] private float fatiguePerBout = 0.12f;
    [SerializeField, Min(1f)] private float roundSeconds = 5f;

    private float opponentStrength;
    private PlayerController challenger;
    private bool choosing;
    private bool wrestling;
    private float playerPower;
    private float opponentPower;
    private float roundEndsAt;
    private float nextOpponentMashAt;
    private float currentDifficulty;
    private AudioClip hitClip;
    private AudioClip coinWinClip;
    private float resultEndsAt;
    private GameObject dialoguePanel;
    private TMP_Text dialogueText;
    private Button sureButton;
    private Button declineButton;
    private UnityAction sureAction;
    private UnityAction declineAction;

    public bool ArmWrestles => armWrestles;

    private void Awake() => opponentStrength = startingStrength;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!armWrestles || activeContest != null || !collision.gameObject.CompareTag("Player")) return;
        challenger = collision.gameObject.GetComponent<PlayerController>();
        if (challenger == null || !challenger.IsPlaying) return;
        challenger.SetInputLocked(true);
        activeContest = this;
        if (GetBoutsPlayed() >= MaximumBoutsPerPlayer)
        {
            ShowResult("THREE BOUTS. YOU'RE DONE.");
            return;
        }
        choosing = true;
        ShowChoiceUi();
    }

    private void Update()
    {
        if (challenger == null) return;
        if (choosing)
        {
            if (PlayerSlotInput.InventoryCancelPressed(challenger.PlayerSlot)) ShowResult("NOT A CHANCE.");
            else if (PlayerSlotInput.AttackPressed(challenger.PlayerSlot)) BeginRound();
            return;
        }
        if (wrestling) UpdateRound();
        else if (Time.unscaledTime >= resultEndsAt) EndContest();
    }

    private void BeginRound()
    {
        var completedBouts = GetBoutsPlayed();
        if (completedBouts >= MaximumBoutsPerPlayer)
        {
            ShowResult("THREE BOUTS. YOU'RE DONE.");
            return;
        }
        if (challenger.Gold < stake)
        {
            ShowResult("YOU APPEAR TO BE LIGHT 1 COIN FRIEND.");
            return;
        }
        choosing = false;
        wrestling = true;
        playerPower = opponentPower = 0f;
        currentDifficulty = 1f + completedBouts * .35f;
        boutsPlayed[challenger] = completedBouts + 1;
        roundEndsAt = Time.unscaledTime + roundSeconds;
        nextOpponentMashAt = Time.unscaledTime + Random.Range(.1f, .22f);
        HideChoiceButtons();
        SetDialogueText(challenger.PlayerSlot == 1 ? "MASH E!" : "MASH ENTER!");
        LocationMusicDirector.BeginArmWrestleTheme();
    }

    private void UpdateRound()
    {
        var deltaTime = Time.unscaledDeltaTime;
        playerPower = Mathf.Max(0f, playerPower - deltaTime * PowerDrainRate(playerPower));
        opponentPower = Mathf.Max(0f, opponentPower - deltaTime * PowerDrainRate(opponentPower));

        if (PlayerSlotInput.AttackPressed(challenger.PlayerSlot))
        {
            playerPower = Mathf.Clamp01(playerPower + .075f * challenger.ArmWrestleStrength);
            hitClip ??= Resources.Load<AudioClip>("SFX/Hit6");
            challenger.PlayOneShot(hitClip, .7f);
        }

        if (Time.unscaledTime >= nextOpponentMashAt)
        {
            opponentPower = Mathf.Clamp01(opponentPower + Random.Range(.06f, .105f) * opponentStrength * currentDifficulty);
            nextOpponentMashAt = Time.unscaledTime + Random.Range(.1f, .25f) / currentDifficulty;
        }
        if (playerPower >= 1f || opponentPower >= 1f || Time.unscaledTime >= roundEndsAt)
            ResolveRound(playerPower >= opponentPower);
    }

    private static float PowerDrainRate(float power)
    {
        // The final 15% needs sustained, quicker presses rather than one lucky tap.
        return power >= .85f ? .55f : .26f;
    }

    private void ResolveRound(bool playerWon)
    {
        wrestling = false;
        challenger.WeakenArmWrestleStrength(fatiguePerBout);
        opponentStrength = Mathf.Max(.25f, opponentStrength - fatiguePerBout);
        if (playerWon)
        {
            challenger.AddGold(stake);
            coinWinClip ??= Resources.Load<AudioClip>("SFX/CoinPickup");
            challenger.PlayOneShot(coinWinClip);
            ShowResult($"YOU WIN {stake} COIN.");
        }
        else
        {
            challenger.SpendGold(stake);
            ShowResult($"YOU LOSE {stake} COIN.");
        }
    }

    private void ShowChoiceUi()
    {
        ResolveDialogueUi();
        if (dialoguePanel == null) return;
        dialoguePanel.SetActive(true);
        SetDialogueText($"{name.ToUpperInvariant()}: ARM WRESTLE FOR {stake} COIN? ({GetBoutsPlayed()}/{MaximumBoutsPerPlayer})");
        if (sureButton != null)
        {
            SetButtonLabel(sureButton, "SURE!");
            if (declineButton == null)
            {
                declineButton = Instantiate(sureButton, sureButton.transform.parent);
                declineButton.name = "NOT A CHANCE";
                if (declineButton.transform is RectTransform rect) rect.anchoredPosition += new Vector2(150f, 0f);
            }
            sureAction = BeginRound;
            sureButton.onClick.AddListener(sureAction);
            sureButton.gameObject.SetActive(true);
            SetButtonLabel(declineButton, "NOT A CHANCE");
            declineAction = () => ShowResult("NOT A CHANCE.");
            declineButton.onClick.AddListener(declineAction);
            declineButton.gameObject.SetActive(true);
        }
    }

    private void ShowResult(string message)
    {
        choosing = false;
        wrestling = false;
        HideChoiceButtons();
        SetDialogueText(message);
        resultEndsAt = Time.unscaledTime + 1.5f;
    }

    private void EndContest()
    {
        HideChoiceButtons();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        LocationMusicDirector.EndArmWrestleTheme(challenger);
        challenger?.SetInputLocked(false);
        challenger = null;
        choosing = wrestling = false;
        if (activeContest == this) activeContest = null;
    }

    private void OnDisable()
    {
        if (activeContest == this) EndContest();
    }

    private void OnGUI()
    {
        if (!wrestling || challenger == null) return;
        var viewport = MultiplayerCameraController.GetPlayerViewport(challenger.PlayerSlot);
        var pixels = new Rect(viewport.x * Screen.width, (1f - viewport.y - viewport.height) * Screen.height, viewport.width * Screen.width, viewport.height * Screen.height);
        var width = viewport.width < .75f ? 160f : 320f;
        var scale = Mathf.Min(pixels.width / width, pixels.height / 180f);
        var previous = GUI.matrix;
        var previousColor = GUI.color;
        var previousAlignment = GUI.skin.label.alignment;
        var previousFont = GUI.skin.label.font;
        var previousFontSize = GUI.skin.label.fontSize;
        GUI.matrix = Matrix4x4.TRS(new Vector3(pixels.x + (pixels.width - width * scale) * .5f, pixels.y + (pixels.height - 180f * scale) * .5f), Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        GUI.skin.label.font = TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.sourceFontFile : previousFont;
        GUI.skin.label.fontSize = Mathf.RoundToInt(UiTypographyPolicy.ButtonSize);
        DrawPowerBar(new Rect(12, 28, 18, 112), playerPower, "YOU");
        DrawPowerBar(new Rect(width - 30, 28, 18, 112), opponentPower, name.ToUpperInvariant());
        GUI.matrix = previous;
        GUI.color = previousColor;
        GUI.skin.label.alignment = previousAlignment;
        GUI.skin.label.font = previousFont;
        GUI.skin.label.fontSize = previousFontSize;
    }

    private static void DrawPowerBar(Rect rect, float power, string label)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var fill = (rect.height - 6) * Mathf.Clamp01(power);
        GUI.DrawTexture(new Rect(rect.x + 3, rect.yMax - fill, rect.width - 6, fill), Texture2D.whiteTexture);
        GUI.Label(new Rect(rect.x - 18, rect.yMax + 2, rect.width + 36, 16), label);
    }

    private void HideChoiceButtons()
    {
        if (sureAction != null && sureButton != null) sureButton.onClick.RemoveListener(sureAction);
        if (declineAction != null && declineButton != null) declineButton.onClick.RemoveListener(declineAction);
        sureAction = null;
        declineAction = null;
        if (sureButton != null) sureButton.gameObject.SetActive(false);
        if (declineButton != null) declineButton.gameObject.SetActive(false);
    }

    private void SetDialogueText(string message)
    {
        ResolveDialogueUi();
        if (dialogueText != null) dialogueText.text = message;
    }

    private void ResolveDialogueUi()
    {
        var desiredPanel = DialogueUiRegistry.ResolvePanel(challenger != null ? challenger.PlayerSlot : 1);
        if (desiredPanel != dialoguePanel)
        {
            dialoguePanel = desiredPanel;
            dialogueText = null;
            sureButton = null;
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
        if (sureButton == null)
        {
            var found = FindChild(dialoguePanel.transform, "BUTTON");
            sureButton = found != null
                ? found.GetComponent<Button>()
                : dialoguePanel.GetComponentInChildren<Button>(true);
        }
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

    private static void SetButtonLabel(Button button, string label)
    {
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = label;
    }

    private int GetBoutsPlayed()
    {
        return challenger != null && boutsPlayed.TryGetValue(challenger, out var count) ? count : 0;
    }
}
