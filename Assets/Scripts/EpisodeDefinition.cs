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
    }

    [Serializable]
    public sealed class NpcSequence
    {
        [Tooltip("Matches NPCDialogue Episode Npc Id, or the NPC GameObject name when that field is blank.")]
        public string npcId;
        public List<DialogueStage> stages = new();
    }

    public string episodeId = "episode";
    public List<NpcSequence> npcSequences = new();
}
