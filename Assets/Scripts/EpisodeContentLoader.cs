using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads the episode JSON matching the active Unity scene and makes it the
/// authoritative source for NPC dialogue and quest configuration.
/// </summary>
public sealed class EpisodeContentLoader : MonoBehaviour
{
    private const string ResourceFolder = "Episodes";
    private static EpisodeContentLoader instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var root = new GameObject("Episode Content Loader");
        instance = root.AddComponent<EpisodeContentLoader>();
        DontDestroyOnLoad(root);
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
        ApplyToScene(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene(scene);

    private static void ApplyToScene(Scene scene)
    {
        var episode = LoadEpisodeForScene(scene.name, out var source);
        if (episode == null) return;

        var errors = new List<string>();
        var warnings = new List<string>();
        ValidateEpisode(episode, errors, warnings);
        BindCharacters(episode, errors, warnings);

        foreach (var warning in warnings)
            Debug.LogWarning($"EPISODE DATA [{episode.id}]: {warning}");
        foreach (var error in errors)
            Debug.LogError($"EPISODE DATA [{episode.id}]: {error}");

    }

    private static EpisodeData LoadEpisodeForScene(string sceneName, out TextAsset source)
    {
        source = null;
        var candidates = Resources.LoadAll<TextAsset>(ResourceFolder);
        EpisodeData fallback = null;
        TextAsset fallbackSource = null;
        foreach (var candidate in candidates)
        {
            EpisodeData parsed;
            try { parsed = JsonUtility.FromJson<EpisodeData>(candidate.text); }
            catch (Exception exception)
            {
                Debug.LogError($"EPISODE DATA: could not parse Resources/{ResourceFolder}/{candidate.name}.json. {exception.Message}");
                continue;
            }
            if (parsed == null || string.IsNullOrWhiteSpace(parsed.id))
            {
                Debug.LogError($"EPISODE DATA: Resources/{ResourceFolder}/{candidate.name}.json has no episode id.");
                continue;
            }
            fallback ??= parsed;
            fallbackSource ??= candidate;
            if (!string.Equals(parsed.scene?.Trim(), sceneName.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            source = candidate;
            return parsed;
        }

        if (fallback != null && candidates.Length == 1)
        {
            source = fallbackSource;
            Debug.LogWarning($"EPISODE DATA [{fallback.id}]: scene is '{fallback.scene}', but it is the only episode file available; applying it to '{sceneName}'.");
            return fallback;
        }
        if (candidates.Length > 0)
            Debug.LogWarning($"EPISODE DATA: no file in Resources/{ResourceFolder} declares scene '{sceneName}'.");
        return null;
    }

    private static void ValidateEpisode(EpisodeData episode, List<string> errors, List<string> warnings)
    {
        episode.characters ??= Array.Empty<EpisodeCharacterData>();
        episode.dialogues ??= Array.Empty<EpisodeDialogueData>();
        episode.quests ??= Array.Empty<EpisodeQuestData>();
        episode.items ??= Array.Empty<EpisodeItemData>();
        episode.locations ??= Array.Empty<EpisodeLocationData>();

        ValidateUniqueIds("character", episode.characters.Select(value => value.id), errors);
        ValidateUniqueIds("dialogue", episode.dialogues.Select(value => value.id), errors);
        ValidateUniqueIds("quest", episode.quests.Select(value => value.id), errors);
        ValidateUniqueIds("item", episode.items.Select(value => value.id), errors);
        ValidateUniqueIds("location", episode.locations.Select(value => value.id), errors);

        var dialogues = IdSet(episode.dialogues.Select(value => value.id));
        var characters = IdSet(episode.characters.Select(value => value.id));
        var items = IdSet(episode.items.Select(value => value.id));
        var locations = IdSet(episode.locations.Select(value => value.id));

        foreach (var character in episode.characters)
        {
            if (string.IsNullOrWhiteSpace(character.sceneObject) && string.IsNullOrWhiteSpace(character.sceneBinding))
                errors.Add($"character '{character.id}' has no sceneObject.");
            if (string.IsNullOrWhiteSpace(character.interactionDialogue))
                errors.Add($"character '{character.id}' has no interactionDialogue. Unity would otherwise show placeholder Inspector text.");
            else if (!dialogues.Contains(character.interactionDialogue))
                errors.Add($"character '{character.id}' refers to missing dialogue '{character.interactionDialogue}'.");
        }

        foreach (var quest in episode.quests)
        {
            if (!string.IsNullOrWhiteSpace(quest.questGiver) && !characters.Contains(quest.questGiver))
                errors.Add($"quest '{quest.id}' refers to missing giver '{quest.questGiver}'.");
            CheckDialogue(quest.id, "offerDialogue", quest.offerDialogue, dialogues, errors);
            CheckDialogue(quest.id, "activeDialogue", quest.activeDialogue, dialogues, errors);
            CheckDialogue(quest.id, "completionDialogue", quest.completionDialogue, dialogues, errors);
            if (!string.IsNullOrWhiteSpace(quest.requiredItem) && !items.Contains(quest.requiredItem))
                errors.Add($"quest '{quest.id}' requires missing item '{quest.requiredItem}'.");
            foreach (var objective in quest.objectives ?? Array.Empty<EpisodeObjectiveData>())
            {
                if (string.Equals(objective.type, "enterLocation", StringComparison.OrdinalIgnoreCase) && !locations.Contains(objective.target))
                    errors.Add($"quest '{quest.id}' objective refers to missing location '{objective.target}'.");
                if (IsItemObjective(objective.type) && !items.Contains(objective.target))
                    errors.Add($"quest '{quest.id}' objective refers to missing item '{objective.target}'.");
            }
            foreach (var reward in quest.rewards ?? Array.Empty<EpisodeRewardData>())
                if (string.Equals(reward.type, "item", StringComparison.OrdinalIgnoreCase) && !items.Contains(reward.target))
                    errors.Add($"quest '{quest.id}' rewards missing item '{reward.target}'.");
        }

        foreach (var character in episode.characters)
        {
            var placements = episode.locations.Count(location =>
                location.characters != null && location.characters.Contains(character.id, StringComparer.OrdinalIgnoreCase));
            if (placements == 0) warnings.Add($"character '{character.id}' is not listed in any location.");
            if (placements > 1) warnings.Add($"character '{character.id}' is listed in {placements} locations.");
        }
    }

    private static void BindCharacters(EpisodeData episode, List<string> errors, List<string> warnings)
    {
        var dialogueById = episode.dialogues
            .Where(value => !string.IsNullOrWhiteSpace(value.id))
            .GroupBy(value => value.id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var itemById = episode.items
            .Where(value => !string.IsNullOrWhiteSpace(value.id))
            .GroupBy(value => value.id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var character in episode.characters)
        {
            if (!string.IsNullOrWhiteSpace(character.sceneBinding))
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(character.sceneObject) || string.IsNullOrWhiteSpace(character.interactionDialogue)) continue;
            var matches = FindSceneObjects(character.sceneObject);
            if (matches.Count == 0)
            {
                errors.Add($"character '{character.id}' expects scene object '{character.sceneObject}', but none exists.");
                continue;
            }
            if (matches.Count > 1)
            {
                errors.Add($"character '{character.id}' expects one scene object named '{character.sceneObject}', but found {matches.Count}.");
                continue;
            }
            var npc = matches[0].GetComponent<NPCDialogue>();
            if (npc == null)
            {
                npc = matches[0].AddComponent<NPCDialogue>();
                if (npc == null)
                {
                    errors.Add($"scene object '{character.sceneObject}' could not receive its required NPCDialogue component.");
                    continue;
                }
            }
            if (!dialogueById.TryGetValue(character.interactionDialogue, out var defaultDialogue)) continue;

            var quest = episode.quests.FirstOrDefault(value =>
                string.Equals(value.questGiver, character.id, StringComparison.OrdinalIgnoreCase));
            EpisodeDialogueData completionDialogue = null;
            if (quest != null && !string.IsNullOrWhiteSpace(quest.completionDialogue))
                dialogueById.TryGetValue(quest.completionDialogue, out completionDialogue);

            npc.ApplyEpisodeContent(
                ConvertLines(defaultDialogue),
                completionDialogue != null ? ConvertLines(completionDialogue) : null,
                quest != null ? ConvertQuest(quest, itemById, dialogueById, warnings) : null);
        }
    }

    private static NpcEpisodeQuestConfig ConvertQuest(
        EpisodeQuestData quest,
        Dictionary<string, EpisodeItemData> items,
        Dictionary<string, EpisodeDialogueData> dialogues,
        List<string> warnings)
    {
        var result = new NpcEpisodeQuestConfig
        {
            Id = quest.id,
            Title = string.IsNullOrWhiteSpace(quest.title) ? quest.id : quest.title,
            Description = quest.description,
            IconKey = StripResourceFolder(quest.icon, "QuestIcons/"),
            Target = Math.Max(1, quest.objectives?.FirstOrDefault()?.count ?? 1),
            RequiredItemId = quest.requiredItem,
            ConsumeRequiredItem = HasCompletionEffect(quest, "consumeItem", quest.requiredItem),
            RequireAcceptance = quest.requiresAcceptance,
            AcceptedDialogue = "GOOD. GET TO IT.",
            RefusedDialogue = "VERY WELL."
        };

        if (!string.IsNullOrWhiteSpace(quest.activeDialogue) && dialogues.TryGetValue(quest.activeDialogue, out var reminder))
            result.ReminderDialogue = FirstResolvedText(reminder);

        var reward = quest.rewards?.FirstOrDefault();
        if (reward == null) return result;
        if (string.Equals(reward.type, "gold", StringComparison.OrdinalIgnoreCase))
        {
            result.RewardKind = TaskListManager.RewardKind.Gold;
            result.GoldReward = Math.Max(0, reward.amount);
        }
        else if (string.Equals(reward.type, "item", StringComparison.OrdinalIgnoreCase))
        {
            result.RewardKind = TaskListManager.RewardKind.Item;
            result.RewardItemId = reward.target;
            if (items.TryGetValue(reward.target ?? string.Empty, out var item))
            {
                result.RewardItemName = item.displayName;
                result.RewardItemDescription = item.description;
                result.RewardItemIcon = LoadSprite(item.icon);
                if (result.RewardItemIcon == null && !string.IsNullOrWhiteSpace(item.icon))
                    warnings.Add($"reward item '{item.id}' icon '{item.icon}' could not be loaded as a Sprite.");
            }
        }
        return result;
    }

    private static List<DialogueLine> ConvertLines(EpisodeDialogueData dialogue)
    {
        var result = new List<DialogueLine>();
        foreach (var line in dialogue.lines ?? Array.Empty<EpisodeDialogueLineData>())
        {
            var playerLine = string.Equals(line.speaker, "player", StringComparison.OrdinalIgnoreCase);
            result.Add(new DialogueLine
            {
                speaker = playerLine ? DialogueLine.Speaker.Player : DialogueLine.Speaker.Npc,
                text = line.text,
                pipText = FirstNonEmpty(line.pipText, line.variants?.pip),
                bronchText = FirstNonEmpty(line.brambleText, line.bronchText, line.variants?.bramble, line.variants?.bronch)
            });
        }
        return result;
    }

    private static List<GameObject> FindSceneObjects(string exactName)
    {
        return FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(value => value != null && value.gameObject.scene.IsValid() &&
                value.name.Trim().Equals(exactName.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(value => value.gameObject).ToList();
    }

    private static void ValidateUniqueIds(string kind, IEnumerable<string> values, List<string> errors)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in values)
        {
            if (string.IsNullOrWhiteSpace(id)) { errors.Add($"a {kind} has no id."); continue; }
            if (!seen.Add(id)) errors.Add($"duplicate {kind} id '{id}'.");
            if (!IsSafeId(id)) errors.Add($"{kind} id '{id}' must use uppercase letters, numbers and underscores only.");
        }
    }

    private static bool IsSafeId(string id) => id.All(value => char.IsUpper(value) || char.IsDigit(value) || value == '_');
    private static HashSet<string> IdSet(IEnumerable<string> values) => new(values.Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
    private static bool IsItemObjective(string type) => string.Equals(type, "collectItem", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "turnInItem", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "useItem", StringComparison.OrdinalIgnoreCase);
    private static bool HasCompletionEffect(EpisodeQuestData quest, string type, string target) => quest.completionEffects == null || quest.completionEffects.Length == 0 || quest.completionEffects.Any(value => string.Equals(value.type, type, StringComparison.OrdinalIgnoreCase) && (string.IsNullOrWhiteSpace(target) || string.Equals(value.target, target, StringComparison.OrdinalIgnoreCase)));
    private static void CheckDialogue(string quest, string field, string id, HashSet<string> dialogues, List<string> errors) { if (!string.IsNullOrWhiteSpace(id) && !dialogues.Contains(id)) errors.Add($"quest '{quest}' {field} refers to missing dialogue '{id}'."); }
    private static string StripResourceFolder(string value, string prefix) => !string.IsNullOrWhiteSpace(value) && value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? value[prefix.Length..] : value;
    private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;
    private static string FirstResolvedText(EpisodeDialogueData dialogue) { var line = dialogue.lines?.FirstOrDefault(); return line == null ? "I'M WAITING." : FirstNonEmpty(line.text, line.pipText, line.brambleText, line.variants?.pip, line.variants?.bramble); }
    private static Sprite LoadSprite(string path) { if (string.IsNullOrWhiteSpace(path)) return null; var direct = Resources.Load<Sprite>(path); if (direct != null) return direct; var all = Resources.LoadAll<Sprite>(path); return all.Length > 0 ? all[0] : null; }
}

[Serializable] public sealed class EpisodeData { public string id; public string title; public string scene; public EpisodeLocationData[] locations; public EpisodeCharacterData[] characters; public EpisodeDialogueData[] dialogues; public EpisodeQuestData[] quests; public EpisodeItemData[] items; }
[Serializable] public sealed class EpisodeLocationData { public string id; public string displayName; public string[] characters; }
[Serializable] public sealed class EpisodeCharacterData { public string id; public string displayName; public string sceneObject; public string sceneBinding; public string interactionDialogue; }
[Serializable] public sealed class EpisodeDialogueData { public string id; public EpisodeDialogueLineData[] lines; }
[Serializable] public sealed class EpisodeDialogueLineData { public string speaker; public string text; public string pipText; public string brambleText; public string bronchText; public EpisodeDialogueVariants variants; }
[Serializable] public sealed class EpisodeDialogueVariants { public string pip; public string bramble; public string bronch; }
[Serializable] public sealed class EpisodeQuestData { public string id; public string title; public string description; public string icon; public string questGiver; public string offerDialogue; public string activeDialogue; public string completionDialogue; public string requiredItem; public bool requiresAcceptance; public EpisodeObjectiveData[] objectives; public EpisodeRewardData[] rewards; public EpisodeEffectData[] completionEffects; }
[Serializable] public sealed class EpisodeObjectiveData { public string type; public string target; public int count = 1; }
[Serializable] public sealed class EpisodeRewardData { public string type; public string target; public int amount; }
[Serializable] public sealed class EpisodeEffectData { public string type; public string target; }
[Serializable] public sealed class EpisodeItemData { public string id; public string displayName; public string description; public string icon; }
