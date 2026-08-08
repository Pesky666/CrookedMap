using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public sealed class TankardShuffleOpponent : MonoBehaviour
{
    private enum State { None, Choosing, Shuffling, Selecting, Result }

    private static TankardShuffleOpponent activeGame;

    [Header("Tankard Shuffle")]
    [SerializeField] private bool offersTankardShuffle = true;
    [Header("Authored UI")]
    [Tooltip("The Canvas child named CupAndBallGame. It is visible only during a shuffle round.")]
    [SerializeField] private GameObject cupAndBallGame;
    [Tooltip("The Cup1, Cup2, and Cup3 RectTransforms under CupAndBallGame, ordered left to right at rest.")]
    [SerializeField] private RectTransform[] cups = new RectTransform[3];
    [Tooltip("The Ball child under CupAndBallGame. It is revealed under the correct cup before and after a round.")]
    [SerializeField] private GameObject ball;
    [SerializeField, Min(1)] private int swapCount = 3;
    [SerializeField, Min(.05f)] private float secondsPerSwap = .45f;
    [SerializeField, Min(1)] private int entryCost = 1;
    [SerializeField, Min(1)] private int winPayout = 2;
    [SerializeField] private Vector2 ballOffset = new(0f, -40f);
    [SerializeField, Min(1f)] private float revealCupLift = 42f;
    [SerializeField, TextArea] private string winDialogue = "YOU FOUND IT!";
    [SerializeField, TextArea] private string loseDialogue = "NO BALL. SAD TIMES.";

    private PlayerController challenger;
    private State state;
    private int ballCupIndex;
    private int selectedPosition;
    private int completedSwaps;
    private int firstCup;
    private int secondCup;
    private Vector3 firstStart;
    private Vector3 secondStart;
    private float swapStartedAt;
    private float revealEndsAt;
    private float resultEndsAt;
    private bool cupLifted;
    private Vector2 liftedCupRestPosition;
    private GameObject dialoguePanel;
    private TMP_Text dialogueText;
    private Button acceptButton;
    private Button declineButton;
    private UnityAction acceptAction;
    private UnityAction declineAction;
    private AudioClip coinWinClip;
    private AudioClip loseClip;

    public bool OffersTankardShuffle => offersTankardShuffle;

    private void Awake()
    {
        ResolveAuthoredUi();
        if (cupAndBallGame != null) cupAndBallGame.SetActive(false);
        if (ball != null) ball.SetActive(false);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!offersTankardShuffle || activeGame != null || !collision.gameObject.CompareTag("Player")) return;
        challenger = collision.gameObject.GetComponent<PlayerController>();
        if (challenger == null || !challenger.IsPlaying) return;
        if (!HasAuthoredTable())
        {
            Debug.LogWarning($"{name} needs three authored Cup transforms and an authored Ball.", this);
            challenger = null;
            return;
        }

        activeGame = this;
        challenger.SetInputLocked(true);
        state = State.Choosing;
        ShowOffer();
    }

    private void Update()
    {
        if (challenger == null) return;
        switch (state)
        {
            case State.Choosing:
                if (PlayerSlotInput.InventoryCancelPressed(challenger.PlayerSlot)) ShowResult("NOT A CHANCE.");
                else if (PlayerSlotInput.AttackPressed(challenger.PlayerSlot)) BeginRound();
                break;
            case State.Shuffling:
                UpdateShuffle();
                break;
            case State.Selecting:
                UpdateSelection();
                break;
            case State.Result:
                if (Time.unscaledTime >= resultEndsAt) EndGame();
                break;
        }
    }

    private void BeginRound()
    {
        if (challenger.Gold < entryCost)
        {
            ShowResult($"YOU NEED {entryCost} COIN.");
            return;
        }
        challenger.SpendGold(entryCost);
        state = State.Shuffling;
        HideChoiceButtons();
        cupAndBallGame.SetActive(true);
        ballCupIndex = Random.Range(0, cups.Length);
        selectedPosition = 0;
        completedSwaps = 0;
        RevealBallPosition();
        SetDialogueText("WATCH THE BALL.");
        revealEndsAt = Time.unscaledTime + .65f;
    }

    private void UpdateShuffle()
    {
        if (Time.unscaledTime < revealEndsAt) return;
        if (ball.activeSelf)
        {
            ball.SetActive(false);
            RestoreLiftedCup();
        }
        if (swapStartedAt <= 0f) BeginNextSwap();

        var progress = Mathf.Clamp01((Time.unscaledTime - swapStartedAt) / secondsPerSwap);
        cups[firstCup].position = Vector3.Lerp(firstStart, secondStart, progress);
        cups[secondCup].position = Vector3.Lerp(secondStart, firstStart, progress);
        if (progress < 1f) return;

        completedSwaps++;
        swapStartedAt = 0f;
        if (completedSwaps < swapCount) return;
        state = State.Selecting;
        SetDialogueText(SelectionText());
    }

    private void BeginNextSwap()
    {
        firstCup = Random.Range(0, cups.Length);
        do secondCup = Random.Range(0, cups.Length); while (secondCup == firstCup);
        firstStart = cups[firstCup].position;
        secondStart = cups[secondCup].position;
        swapStartedAt = Time.unscaledTime;
    }

    private void UpdateSelection()
    {
        if (PlayerSlotInput.HorizontalNavigationLeftPressed(challenger.PlayerSlot))
        {
            selectedPosition = (selectedPosition + cups.Length - 1) % cups.Length;
            SetDialogueText(SelectionText());
        }
        else if (PlayerSlotInput.HorizontalNavigationRightPressed(challenger.PlayerSlot))
        {
            selectedPosition = (selectedPosition + 1) % cups.Length;
            SetDialogueText(SelectionText());
        }
        else if (PlayerSlotInput.AttackPressed(challenger.PlayerSlot))
        {
            var selectedCup = CupAtRestPosition(selectedPosition);
            RevealBallPosition();
            if (selectedCup == ballCupIndex)
            {
                challenger.AddGold(winPayout);
                coinWinClip ??= Resources.Load<AudioClip>("SFX/CoinPickup");
                challenger.PlayOneShot(coinWinClip);
                ShowResult(winDialogue);
            }
            else
            {
                loseClip ??= Resources.Load<AudioClip>("SFX/FishFail");
                challenger.PlayOneShot(loseClip);
                ShowResult(loseDialogue);
            }
        }
    }

    private int CupAtRestPosition(int position)
    {
        var ordered = new List<int> { 0, 1, 2 };
        ordered.Sort((left, right) => cups[left].position.x.CompareTo(cups[right].position.x));
        return ordered[Mathf.Clamp(position, 0, ordered.Count - 1)];
    }

    private string SelectionText()
    {
        var result = "LEFT / RIGHT. INTERACT.\n";
        for (var index = 0; index < cups.Length; index++)
            result += index == selectedPosition ? $"< {index + 1} > " : $"  {index + 1}   ";
        return result;
    }

    private void ShowOffer()
    {
        ResolveDialogueUi();
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        SetDialogueText($"{name.ToUpperInvariant()}: TANKARD SHUFFLE? {entryCost} COIN.");
        if (acceptButton == null) return;
        SetButtonLabel(acceptButton, "SURE!");
        if (declineButton == null)
        {
            declineButton = Instantiate(acceptButton, acceptButton.transform.parent);
            declineButton.name = "NOT A CHANCE";
            if (declineButton.transform is RectTransform rect) rect.anchoredPosition += new Vector2(150f, 0f);
        }
        acceptAction = BeginRound;
        acceptButton.onClick.AddListener(acceptAction);
        acceptButton.gameObject.SetActive(true);
        SetButtonLabel(declineButton, "NOT A CHANCE");
        declineAction = () => ShowResult("NOT A CHANCE.");
        declineButton.onClick.AddListener(declineAction);
        declineButton.gameObject.SetActive(true);
    }

    private void ShowResult(string message)
    {
        HideChoiceButtons();
        state = State.Result;
        SetDialogueText(message);
        resultEndsAt = Time.unscaledTime + 1.5f;
    }

    private void EndGame()
    {
        HideChoiceButtons();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (ball != null) ball.SetActive(false);
        RestoreLiftedCup();
        if (cupAndBallGame != null) cupAndBallGame.SetActive(false);
        challenger?.SetInputLocked(false);
        challenger = null;
        state = State.None;
        swapStartedAt = 0f;
        if (activeGame == this) activeGame = null;
    }

    private void OnDisable()
    {
        if (activeGame == this) EndGame();
    }

    private bool HasAuthoredTable() => cupAndBallGame != null && ball != null && cups != null && cups.Length == 3 &&
        cups[0] != null && cups[1] != null && cups[2] != null;

    private void RevealBallPosition()
    {
        if (ball == null || ballCupIndex < 0 || ballCupIndex >= cups.Length) return;
        var ballTransform = ball.transform as RectTransform;
        if (ballTransform == null) return;
        liftedCupRestPosition = cups[ballCupIndex].anchoredPosition;
        cups[ballCupIndex].anchoredPosition += Vector2.up * revealCupLift;
        cupLifted = true;
        ballTransform.anchoredPosition = liftedCupRestPosition + ballOffset;
        ball.SetActive(true);
    }

    private void RestoreLiftedCup()
    {
        if (!cupLifted || ballCupIndex < 0 || ballCupIndex >= cups.Length) return;
        cups[ballCupIndex].anchoredPosition = liftedCupRestPosition;
        cupLifted = false;
    }

    private void ResolveAuthoredUi()
    {
        if (cupAndBallGame != null) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            var found = FindChild(canvas.transform, "CupAndBallGame");
            if (found == null) continue;
            cupAndBallGame = found.gameObject;
            break;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ResolveAuthoredUi();
    }
#endif

    private void HideChoiceButtons()
    {
        if (acceptAction != null && acceptButton != null) acceptButton.onClick.RemoveListener(acceptAction);
        if (declineAction != null && declineButton != null) declineButton.onClick.RemoveListener(declineAction);
        acceptAction = null;
        declineAction = null;
        if (acceptButton != null) acceptButton.gameObject.SetActive(false);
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
            acceptButton = null;
            declineButton = null;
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
        if (acceptButton == null)
        {
            var found = FindChild(dialoguePanel.transform, "BUTTON");
            acceptButton = found != null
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
}
