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

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    public void ReloadDefinitions()
    {
        loadedEpisodes.Clear();
        foreach (var episode in episodes)
            if (episode != null && !loadedEpisodes.Contains(episode)) loadedEpisodes.Add(episode);
        foreach (var episode in Resources.LoadAll<EpisodeDefinition>("Episodes"))
            if (episode != null && !loadedEpisodes.Contains(episode)) loadedEpisodes.Add(episode);
    }

    public IReadOnlyList<EpisodeDefinition.ConversationLine> TalkTo(
        string npcId,
        string fallbackDialogue,
        InventoryManager inventory)
    {
        if (!TryFindSequence(npcId, out var episode, out var sequence) || sequence.stages.Count == 0)
            return CreateFallbackConversation(fallbackDialogue);

        var progressKey = episode.episodeId + ":" + sequence.npcId;
        var stageIndex = currentStages.TryGetValue(progressKey, out var savedIndex) ? savedIndex : 0;
        stageIndex = Mathf.Clamp(stageIndex, 0, sequence.stages.Count - 1);
        var stage = sequence.stages[stageIndex];

        UnlockStageTask(stage);

        var requiresItem = !string.IsNullOrWhiteSpace(stage.requiredItemId);
        var hasRequiredItem = !requiresItem ||
            (inventory != null && inventory.HasItem(stage.requiredItemId));

        if (requiresItem && hasRequiredItem)
        {
            if (stage.consumeRequiredItem) inventory.RemoveItem(stage.requiredItemId);
            if (!string.IsNullOrWhiteSpace(stage.advanceAfterTaskId))
                TaskListManager.Instance?.TurnInTask(stage.advanceAfterTaskId,
                    inventory != null ? inventory.GetComponent<PlayerController>() : null);
        }

        // A task is shared world state. Every NPC sequence that watches the same
        // task resolves against it independently, so one action can update any
        // number of NPCs. Walk through already-satisfied stages as well, rather
        // than making the player repeat a conversation for each reaction.
        while (stageIndex < sequence.stages.Count - 1 &&
               !string.IsNullOrWhiteSpace(stage.advanceAfterTaskId) &&
               TaskListManager.Instance != null &&
               TaskListManager.Instance.IsTaskComplete(stage.advanceAfterTaskId) &&
               hasRequiredItem)
        {
            stageIndex++;
            currentStages[progressKey] = stageIndex;
            stage = sequence.stages[stageIndex];
            UnlockStageTask(stage);

            requiresItem = !string.IsNullOrWhiteSpace(stage.requiredItemId);
            hasRequiredItem = !requiresItem ||
                (inventory != null && inventory.HasItem(stage.requiredItemId));
        }

        return stage.conversation != null && stage.conversation.Count > 0
            ? stage.conversation
            : CreateFallbackConversation(string.IsNullOrWhiteSpace(stage.dialogue) ? fallbackDialogue : stage.dialogue);
    }

    public bool HasEpisode(string npcId)
    {
        return TryFindSequence(npcId, out _, out _);
    }

    private static IReadOnlyList<EpisodeDefinition.ConversationLine> CreateFallbackConversation(string dialogue)
    {
        return new[]
        {
            new EpisodeDefinition.ConversationLine
            {
                speaker = EpisodeDefinition.Speaker.Npc,
                text = dialogue
            }
        };
    }

    private static void UnlockStageTask(EpisodeDefinition.DialogueStage stage)
    {
        if (string.IsNullOrWhiteSpace(stage.unlockTaskId) || TaskListManager.Instance == null) return;
        var title = string.IsNullOrWhiteSpace(stage.unlockTaskTitle)
            ? stage.unlockTaskId
            : stage.unlockTaskTitle;
        TaskListManager.Instance.UnlockTask(stage.unlockTaskId, title, Mathf.Max(1, stage.unlockTaskTarget),
            reward: stage.rewardKind, goldReward: stage.goldReward, rewardItemId: stage.rewardItemId,
            rewardItemName: stage.rewardItemName, rewardItemDescription: stage.rewardItemDescription,
            rewardItemIcon: stage.rewardItemIcon);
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
