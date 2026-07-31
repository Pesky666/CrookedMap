using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class EpisodeManager : MonoBehaviour
{
    public static EpisodeManager Instance { get; private set; }

    [Tooltip("Optional explicit assets. Episode assets under Resources/Episodes are loaded automatically.")]
    [SerializeField] private List<EpisodeDefinition> episodes = new();

    private readonly List<EpisodeDefinition> loadedEpisodes = new();
    private readonly Dictionary<string, int> currentStages = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        ReloadDefinitions();
    }

    public void ReloadDefinitions()
    {
        loadedEpisodes.Clear();
        foreach (var episode in episodes)
            if (episode != null && !loadedEpisodes.Contains(episode)) loadedEpisodes.Add(episode);
        foreach (var episode in Resources.LoadAll<EpisodeDefinition>("Episodes"))
            if (episode != null && !loadedEpisodes.Contains(episode)) loadedEpisodes.Add(episode);
    }

    public string TalkTo(string npcId, string fallbackDialogue)
    {
        if (!TryFindSequence(npcId, out var episode, out var sequence) || sequence.stages.Count == 0)
            return fallbackDialogue;

        var progressKey = episode.episodeId + ":" + sequence.npcId;
        var stageIndex = currentStages.TryGetValue(progressKey, out var savedIndex) ? savedIndex : 0;
        stageIndex = Mathf.Clamp(stageIndex, 0, sequence.stages.Count - 1);
        var stage = sequence.stages[stageIndex];

        UnlockStageTask(stage);

        var requiresItem = !string.IsNullOrWhiteSpace(stage.requiredItemId);
        var hasRequiredItem = !requiresItem ||
            (InventoryManager.Instance != null && InventoryManager.Instance.HasItem(stage.requiredItemId));

        if (requiresItem && hasRequiredItem)
        {
            if (stage.consumeRequiredItem) InventoryManager.Instance.RemoveItem(stage.requiredItemId);
            if (!string.IsNullOrWhiteSpace(stage.advanceAfterTaskId))
                TaskListManager.Instance?.CompleteTask(stage.advanceAfterTaskId);
        }

        if (stageIndex < sequence.stages.Count - 1 &&
            !string.IsNullOrWhiteSpace(stage.advanceAfterTaskId) &&
            TaskListManager.Instance != null &&
            TaskListManager.Instance.IsTaskComplete(stage.advanceAfterTaskId) &&
            hasRequiredItem)
        {
            stageIndex++;
            currentStages[progressKey] = stageIndex;
            stage = sequence.stages[stageIndex];
            UnlockStageTask(stage);
        }

        return string.IsNullOrWhiteSpace(stage.dialogue) ? fallbackDialogue : stage.dialogue;
    }

    public bool HasEpisode(string npcId)
    {
        return TryFindSequence(npcId, out _, out _);
    }

    private static void UnlockStageTask(EpisodeDefinition.DialogueStage stage)
    {
        if (string.IsNullOrWhiteSpace(stage.unlockTaskId) || TaskListManager.Instance == null) return;
        var title = string.IsNullOrWhiteSpace(stage.unlockTaskTitle)
            ? stage.unlockTaskId
            : stage.unlockTaskTitle;
        TaskListManager.Instance.UnlockTask(stage.unlockTaskId, title, Mathf.Max(1, stage.unlockTaskTarget));
    }

    private bool TryFindSequence(
        string npcId,
        out EpisodeDefinition matchingEpisode,
        out EpisodeDefinition.NpcSequence matchingSequence)
    {
        foreach (var episode in loadedEpisodes)
        {
            var sequence = episode.npcSequences.Find(candidate =>
                string.Equals(candidate.npcId, npcId, StringComparison.OrdinalIgnoreCase));
            if (sequence == null) continue;
            matchingEpisode = episode;
            matchingSequence = sequence;
            return true;
        }
        matchingEpisode = null;
        matchingSequence = null;
        return false;
    }
}
