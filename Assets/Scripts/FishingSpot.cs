using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public sealed class FishingSpot : MonoBehaviour
{
    private enum State { Idle, WaitingForBite, Bite }

    [System.Serializable]
    private sealed class CatchOutcome
    {
        [SerializeField] private string displayName = "FISH";
        [SerializeField, Min(0f)] private float weight = 1f;
        [SerializeField] private bool isFish = true;
        [SerializeField] private bool addToInventory = true;
        [SerializeField] private string inventoryItemId = "FISH";
        [SerializeField, TextArea] private string inventoryDescription = "WET. PROBABLY ALIVE.";
        [SerializeField] private Sprite inventoryIcon;

        public float Weight => weight;
        public bool IsFish => isFish;

        public void Award(PlayerController player)
        {
            if (player == null || !addToInventory) return;
            player.Inventory?.AddItem(inventoryItemId, displayName, inventoryDescription, inventoryIcon, isFish);
        }
    }

    private static readonly List<FishingSpot> spots = new();
    private readonly HashSet<PlayerController> nearbyPlayers = new();

    [Header("Authored visuals")]
    [SerializeField] private GameObject bobberSpawnPoint;
    [SerializeField] private AudioClip floatLandClip;
    [SerializeField] private AudioClip fishOnClip;
    [SerializeField] private AudioClip fishFailClip;
    [SerializeField] private AudioClip biteAlertClip;
    [SerializeField] private GameObject fishingTimer;
    [Header("Timing")]
    [SerializeField, Min(0.1f)] private float minimumBiteDelay = 1.2f;
    [SerializeField, Min(0.1f)] private float maximumBiteDelay = 2.5f;
    [SerializeField, Min(0.1f)] private float biteWindowSeconds = 0.65f;
    [Header("Catch")]
    [SerializeField] private CatchOutcome[] catchOutcomes;

    private PlayerController fisher;
    private State state;
    private float biteAt;
    private float biteEndsAt;
    private float biteStartedAt;
    private Vector3 fishingTimerBaseScale = Vector3.one;
    private readonly List<SpriteRenderer> timerSpriteRenderers = new();
    private readonly List<Color> timerSpriteColors = new();
    private readonly List<Graphic> timerGraphics = new();
    private readonly List<Color> timerGraphicColors = new();

    private void Awake()
    {
        if (!spots.Contains(this)) spots.Add(this);
        var trigger = GetComponent<Collider2D>();
        trigger.isTrigger = true;
        fishOnClip ??= Resources.Load<AudioClip>("SFX/FishOn");
        fishFailClip ??= Resources.Load<AudioClip>("SFX/FishFail");
        biteAlertClip ??= Resources.Load<AudioClip>("SFX/ButtonBeep");
        ResolveFishingTimer();
        if (bobberSpawnPoint != null) bobberSpawnPoint.SetActive(false);
    }

    private void OnDestroy() => spots.Remove(this);

    private void Update()
    {
        if (fisher == null) return;
        fisher.SetFishingPresentation(true, BobberIsLeftOf(fisher));
        if (!nearbyPlayers.Contains(fisher))
        {
            Finish(false, false);
            return;
        }
        if (state == State.WaitingForBite && Time.time >= biteAt)
        {
            state = State.Bite;
            biteStartedAt = Time.time;
            biteEndsAt = Time.time + biteWindowSeconds;
            fisher.PlayOneShot(biteAlertClip, 0.7f);
        }
        else if (state == State.Bite && Time.time >= biteEndsAt)
        {
            ResetBiteTimer();
        }

        UpdateFishingTimerFlash();

    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        nearbyPlayers.Add(player);
        if (state == State.Idle) player.SetFishingPromptVisible(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        nearbyPlayers.Remove(player);
        player.SetFishingPromptVisible(HasAvailableSpotFor(player));
        if (player == fisher) Finish(false, false);
    }

    public static bool TryHandleAction(PlayerController player)
    {
        if (player == null) return false;
        foreach (var spot in spots)
        {
            if (spot != null && spot.fisher == player)
            {
                spot.ResolveFishingAction();
                return true;
            }
        }
        FishingSpot closest = null;
        var closestDistance = float.PositiveInfinity;
        foreach (var spot in spots)
        {
            if (spot == null || !spot.CanStart(player)) continue;
            var distance = ((Vector2)spot.transform.position - (Vector2)player.transform.position).sqrMagnitude;
            if (distance >= closestDistance) continue;
            closest = spot;
            closestDistance = distance;
        }
        if (closest == null) return false;
        closest.StartFishing(player);
        return true;
    }

    private bool CanStart(PlayerController player) =>
        state == State.Idle && nearbyPlayers.Contains(player) && player.IsPlaying && !player.IsInputLocked;

    private static bool HasAvailableSpotFor(PlayerController player)
    {
        foreach (var spot in spots)
            if (spot != null && spot.state == State.Idle && spot.nearbyPlayers.Contains(player)) return true;
        return false;
    }

    private void StartFishing(PlayerController player)
    {
        fisher = player;
        ResetBiteTimer();
        player.SetFishingPresentation(true, BobberIsLeftOf(player));
        player.SetFishingPromptVisible(false);
        if (bobberSpawnPoint != null) bobberSpawnPoint.SetActive(true);
        SetFishingTimerActive(true);
        player.PlayOneShot(floatLandClip, 0.7f);
    }

    private void ResolveFishingAction()
    {
        if (fisher == null) return;
        if (state != State.Bite)
        {
            FailAndReset();
            return;
        }

        var outcome = RollCatch();
        if (outcome != null) outcome.Award(fisher);
        fisher.PlayOneShot(outcome != null && outcome.IsFish ? fishOnClip : fishFailClip, 0.75f);
        ResetBiteTimer();
    }

    private void FailAndReset()
    {
        if (fisher == null) return;
        fisher.PlayOneShot(fishFailClip, 0.75f);
        ResetBiteTimer();
    }

    private void ResetBiteTimer()
    {
        state = State.WaitingForBite;
        biteAt = Time.time + Random.Range(minimumBiteDelay, maximumBiteDelay);
        biteEndsAt = 0f;
        RestoreFishingTimerColors();
    }

    private void Finish(bool caught, bool playResultSound = true)
    {
        if (fisher == null) return;
        var finishedPlayer = fisher;
        var outcome = caught ? RollCatch() : null;
        if (outcome != null) outcome.Award(finishedPlayer);
        if (playResultSound)
            finishedPlayer.PlayOneShot(outcome != null && outcome.IsFish ? fishOnClip : fishFailClip, 0.75f);
        if (bobberSpawnPoint != null) bobberSpawnPoint.SetActive(false);
        SetFishingTimerActive(false);
        finishedPlayer.SetFishingPresentation(false);
        fisher = null;
        state = State.Idle;
        finishedPlayer.SetFishingPromptVisible(HasAvailableSpotFor(finishedPlayer));
    }

    private bool BobberIsLeftOf(PlayerController player) =>
        bobberSpawnPoint != null && bobberSpawnPoint.transform.position.x < player.transform.position.x;

    private CatchOutcome RollCatch()
    {
        if (catchOutcomes == null || catchOutcomes.Length == 0) return null;
        var totalWeight = 0f;
        foreach (var outcome in catchOutcomes)
            if (outcome != null) totalWeight += outcome.Weight;
        if (totalWeight <= 0f) return null;

        var roll = Random.value * totalWeight;
        foreach (var outcome in catchOutcomes)
        {
            if (outcome == null || outcome.Weight <= 0f) continue;
            roll -= outcome.Weight;
            if (roll <= 0f) return outcome;
        }
        return catchOutcomes[catchOutcomes.Length - 1];
    }

    private void ResolveFishingTimer()
    {
        if (fishingTimer == null)
        {
            var timerTransform = FindChildRecursive(transform, "FishingTimer");
            if (timerTransform != null) fishingTimer = timerTransform.gameObject;
        }
        if (fishingTimer == null)
        {
            Debug.LogWarning($"{name} needs an authored FishingTimer child.", this);
            return;
        }

        timerSpriteRenderers.AddRange(fishingTimer.GetComponentsInChildren<SpriteRenderer>(true));
        foreach (var renderer in timerSpriteRenderers) timerSpriteColors.Add(renderer.color);
        timerGraphics.AddRange(fishingTimer.GetComponentsInChildren<Graphic>(true));
        foreach (var graphic in timerGraphics) timerGraphicColors.Add(graphic.color);
        fishingTimerBaseScale = fishingTimer.transform.localScale;
        fishingTimer.SetActive(false);
    }

    private void SetFishingTimerActive(bool active)
    {
        if (fishingTimer == null) return;
        fishingTimer.SetActive(active);
        if (active) RestoreFishingTimerColors();
    }

    private void UpdateFishingTimerFlash()
    {
        if (state != State.Bite || fishingTimer == null || !fishingTimer.activeSelf) return;
        var blueAmount = (Mathf.Sin((Time.time - biteStartedAt) * 22f) + 1f) * .5f;
        fishingTimer.transform.localScale = fishingTimerBaseScale * Mathf.Lerp(1f, 1.15f, blueAmount);
        for (var index = 0; index < timerSpriteRenderers.Count; index++)
            if (timerSpriteRenderers[index] != null)
                timerSpriteRenderers[index].color = Color.Lerp(timerSpriteColors[index], Color.blue, blueAmount);
        for (var index = 0; index < timerGraphics.Count; index++)
            if (timerGraphics[index] != null)
                timerGraphics[index].color = Color.Lerp(timerGraphicColors[index], Color.blue, blueAmount);
    }

    private void RestoreFishingTimerColors()
    {
        for (var index = 0; index < timerSpriteRenderers.Count; index++)
            if (timerSpriteRenderers[index] != null) timerSpriteRenderers[index].color = timerSpriteColors[index];
        for (var index = 0; index < timerGraphics.Count; index++)
            if (timerGraphics[index] != null) timerGraphics[index].color = timerGraphicColors[index];
        if (fishingTimer != null) fishingTimer.transform.localScale = fishingTimerBaseScale;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return child;
            var nested = FindChildRecursive(child, childName);
            if (nested != null) return nested;
        }
        return null;
    }

}
