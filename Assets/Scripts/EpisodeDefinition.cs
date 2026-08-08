using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Episode", menuName = "Crooked Map/Episode Definition")]
public sealed class EpisodeDefinition : ScriptableObject
{
    public enum Speaker
    {
        Npc,
        Player
    }

    [Serializable]
    public sealed class ConversationLine
    {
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

    [Serializable]
    public sealed class DialogueStage
    {
        [Tooltip("Ordered lines shown one at a time. Leave empty to use the legacy Dialogue field.")]
        public List<ConversationLine> conversation = new();
        [Tooltip("Legacy single-NPC-line fallback for existing episode assets.")]
        [TextArea(2, 5)] public string dialogue;
        [Tooltip("Optional task unlocked when this dialogue is reached.")]
        public string unlockTaskId;
        public string unlockTaskTitle;
        [Min(1)] public int unlockTaskTarget = 1;
        [Tooltip("Complete this task before the next conversation advances to the following stage. Multiple NPC sequences may watch the same task so one action changes all of their dialogue.")]
        public string advanceAfterTaskId;
        [Tooltip("Optional inventory item automatically handed to this NPC during this stage.")]
        public string requiredItemId;
        [Tooltip("Remove the required item from inventory when it is handed over.")]
        public bool consumeRequiredItem = true;
        [Header("Quest Reward")]
        public TaskListManager.RewardKind rewardKind;
        [Min(0)] public int goldReward;
        public string rewardItemId;
        public string rewardItemName;
        [TextArea(2, 3)] public string rewardItemDescription;
        public Sprite rewardItemIcon;
    }

    [Serializable]
    public sealed class NpcSequence
    {
        [Tooltip("Matches NPCDialogue Episode Npc Id, or the NPC GameObject name when that field is blank.")]
        public string npcId;
        public List<DialogueStage> stages = new();
    }

    [Header("Episode Identity")]
    public string episodeId = "episode";
    [Min(1)] public int seasonNumber = 1;
    [Min(1)] public int episodeNumber = 1;
    public string episodeTitle = "EPISODE";

    [Header("Dialogue Sequences")]
    public List<NpcSequence> npcSequences = new();
}
