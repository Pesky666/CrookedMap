using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

/// <summary>
/// A reusable, authored-marker episode ending. It waits for a task to complete,
/// runs an authored actor between two markers, then closes a black iris around it.
/// Attach this to an episode-ending root and assign the scene objects in the Inspector.
/// </summary>
public sealed class EpisodeEndSequence : MonoBehaviour
{
    private enum State
    {
        WaitingForTask,
        WaitingForDialogueToClose,
        RatTravelling,
        ClosingIrisToFinalAperture,
        HoldingIrisOnRat,
        ClosingIrisCompletely,
        Complete
    }

    [Header("Trigger")]
    [SerializeField] private string requiredCompletedTaskId = "RAT_KING";

    [Header("Authored scene objects")]
    [SerializeField] private GameObject lastRat;
    [SerializeField] private Transform lastRatStart;
    [SerializeField] private Transform lastRatEnd;
    [Tooltip("The existing shared dialogue root. The finale waits for its current line to be closed.")]
    [SerializeField] private GameObject dialoguePanel;
    [Tooltip("Existing full-screen Canvas child with IrisClosureOverlay. It draws beneath the title.")]
    [SerializeField] private IrisClosureOverlay irisOverlay;
    [Tooltip("Authored title root. Its children and Animation are responsible for the end-card presentation.")]
    [SerializeField] private GameObject episodeTitle;
    [Tooltip("Optional authored Button beneath the title. It reloads the episode to its normal title screen.")]
    [SerializeField] private Button restartButton;
    [Tooltip("Optional authored objects to hide once this finale begins (for example, a looping background actor).")]
    [SerializeField] private List<GameObject> hideDuringSequence = new();

    [Header("Timing")]
    [Min(0.01f), SerializeField] private float ratSpeed = 3f;
    [Range(0.1f, 0.99f), SerializeField] private float irisHoldClosedPercent = 0.9f;
    [Min(0f), SerializeField] private float holdIrisOnRatSeconds = 3f;
    [Min(0.01f), SerializeField] private float irisCloseSeconds = 1.2f;
    [Min(0.01f), SerializeField] private float finalIrisCloseSeconds = 0.18f;

    private State state;
    private float stateTimer;
    private float irisProgress;

    private void Awake()
    {
        ResolveAuthoredReferences();
        if (lastRat != null) lastRat.SetActive(false);
        irisOverlay?.Hide();
        if (episodeTitle != null) episodeTitle.SetActive(false);
        var titleAnimation = episodeTitle != null ? episodeTitle.GetComponent<Animation>() : null;
        if (titleAnimation != null) titleAnimation.Stop();
        if (restartButton != null) restartButton.onClick.AddListener(RestartToTitle);
    }

    private void Update()
    {
        if (state == State.Complete &&
            (PlayerSlotInput.RestartPressed(1) || PlayerSlotInput.RestartPressed(2)))
        {
            RestartToTitle();
            return;
        }
        switch (state)
        {
            case State.WaitingForTask:
                if (TaskListManager.Instance != null && TaskListManager.Instance.IsTaskComplete(requiredCompletedTaskId))
                    state = State.WaitingForDialogueToClose;
                break;

            case State.WaitingForDialogueToClose:
                if (dialoguePanel == null || !dialoguePanel.activeInHierarchy)
                    BeginRatRun();
                break;

            case State.RatTravelling:
                MoveRatToEnd();
                break;

            case State.ClosingIrisToFinalAperture:
                stateTimer += Time.unscaledDeltaTime;
                irisProgress = Mathf.Clamp01(stateTimer / irisCloseSeconds) * irisHoldClosedPercent;
                UpdateIrisOverlay();
                if (irisProgress >= irisHoldClosedPercent)
                {
                    state = State.HoldingIrisOnRat;
                    stateTimer = 0f;
                }
                break;

            case State.HoldingIrisOnRat:
                stateTimer += Time.unscaledDeltaTime;
                if (stateTimer >= holdIrisOnRatSeconds)
                {
                    state = State.ClosingIrisCompletely;
                    stateTimer = 0f;
                }
                break;

            case State.ClosingIrisCompletely:
                stateTimer += Time.unscaledDeltaTime;
                irisProgress = Mathf.Lerp(irisHoldClosedPercent, 1f,
                    Mathf.Clamp01(stateTimer / finalIrisCloseSeconds));
                UpdateIrisOverlay();
                if (irisProgress >= 1f)
                {
                    state = State.Complete;
                    PlayEpisodeTitle();
                }
                break;
        }
    }

    private void BeginRatRun()
    {
        if (lastRat == null || lastRatStart == null || lastRatEnd == null)
        {
            Debug.LogError($"{name}: assign LAST_RAT, LAST_RAT_START, and LAST_RAT_END.", this);
            enabled = false;
            return;
        }

        lastRat.transform.position = lastRatStart.position;
        SetSequenceObjectsVisible(false);
        lastRat.SetActive(true);
        SetRatVisible(true);
        state = State.RatTravelling;
        LockPlayers(true);
    }

    private void MoveRatToEnd()
    {
        // LAST_RAT is authored hidden at scene start. Keep its renderer enabled even
        // if another scene setting previously hid it; it must be visible at the end marker.
        SetRatVisible(true);
        var ratTransform = lastRat.transform;
        ratTransform.position = Vector3.MoveTowards(
            ratTransform.position,
            lastRatEnd.position,
            ratSpeed * Time.unscaledDeltaTime);

        if ((ratTransform.position - lastRatEnd.position).sqrMagnitude > 0.0001f) return;
        ratTransform.position = lastRatEnd.position;
        state = State.ClosingIrisToFinalAperture;
        stateTimer = 0f;
        LockPlayers(true);
    }

    private void UpdateIrisOverlay()
    {
        if (irisOverlay == null)
        {
            Debug.LogError($"{name}: assign an authored IRIS object with IrisClosureOverlay.", this);
            enabled = false;
            return;
        }
        irisOverlay.SetClosure(irisProgress, lastRat != null ? lastRat.transform : null, Camera.main);
    }

    private void PlayEpisodeTitle()
    {
        if (episodeTitle == null) return;
        episodeTitle.SetActive(true);
        var titleAnimation = episodeTitle.GetComponent<Animation>();
        if (titleAnimation == null) return;
        titleAnimation.Stop();
        titleAnimation.Play();
    }

    private void RestartToTitle()
    {
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.RestartToTitle();
    }

    private void SetRatVisible(bool visible)
    {
        if (lastRat == null) return;
        foreach (var renderer in lastRat.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = visible;
    }

    private void SetSequenceObjectsVisible(bool visible)
    {
        foreach (var sceneObject in hideDuringSequence)
            if (sceneObject != null) sceneObject.SetActive(visible);
    }

    private void ResolveAuthoredReferences()
    {
        lastRat ??= FindSceneObject("LAST_RAT");
        lastRatStart ??= FindSceneObject("LAST_RAT_START")?.transform;
        lastRatEnd ??= FindSceneObject("LAST_RAT_END")?.transform;
        dialoguePanel ??= FindSceneObject("Dialogue");
        irisOverlay ??= FindSceneObject("IRIS")?.GetComponent<IrisClosureOverlay>();
        episodeTitle ??= FindSceneObject("EPISODE_TITLE");
        restartButton ??= FindChildRecursive(episodeTitle != null ? episodeTitle.transform : null, "RestartButton")?.GetComponent<Button>();
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var transform in FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (transform.name.Trim().Equals(objectName, System.StringComparison.OrdinalIgnoreCase))
                return transform.gameObject;
        return null;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null) return null;
        if (parent.name.Trim().Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var found = FindChildRecursive(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    private static void LockPlayers(bool locked)
    {
        foreach (var player in PlayerController.Instances)
            if (player != null && player.IsPlaying) player.SetInputLocked(locked);
    }
}
