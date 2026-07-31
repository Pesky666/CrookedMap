using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PrototypeSceneSetup
{
    static PrototypeSceneSetup()
    {
        EditorApplication.delayCall += ConfigurePrefabs;
    }

    [MenuItem("Crooked Map/Configure Prefabs")]
    public static void ConfigurePrefabs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        ConfigureStarterEpisode();
        ConfigureNpcPrefab();
        ConfigurePlayerPrefab();
    }

    private static void ConfigureStarterEpisode()
    {
        const string resourcesPath = "Assets/Resources";
        const string episodesPath = "Assets/Resources/Episodes";
        const string assetPath = "Assets/Resources/Episodes/Episode_01.asset";
        if (!AssetDatabase.IsValidFolder(resourcesPath))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(episodesPath))
            AssetDatabase.CreateFolder(resourcesPath, "Episodes");
        var existing = AssetDatabase.LoadAssetAtPath<EpisodeDefinition>(assetPath);
        if (existing != null)
        {
            MigrateStarterEpisode(existing);
            return;
        }

        var episode = ScriptableObject.CreateInstance<EpisodeDefinition>();
        episode.episodeId = "episode-01";
        episode.npcSequences.Add(new EpisodeDefinition.NpcSequence
        {
            npcId = "NPC_1",
            stages = new System.Collections.Generic.List<EpisodeDefinition.DialogueStage>
            {
                new()
                {
                    dialogue = "KILL TEN RATS. STANDARD RATES.",
                    unlockTaskId = "KILL_RATS",
                    unlockTaskTitle = "KILL 10 RATS",
                    unlockTaskTarget = 10,
                    advanceAfterTaskId = "KILL_RATS"
                },
                new()
                {
                    dialogue = "TEN RATS. IMPRESSIVELY LITERAL."
                }
            }
        });
        AssetDatabase.CreateAsset(episode, assetPath);
        AssetDatabase.SaveAssets();
    }

    private static void MigrateStarterEpisode(EpisodeDefinition episode)
    {
        if (episode.episodeId != "episode-01" || episode.npcSequences.Count == 0) return;
        var sequence = episode.npcSequences[0];
        if (sequence.stages.Count < 2 || sequence.stages[0].unlockTaskId != "T") return;

        sequence.stages[0].dialogue = "KILL TEN RATS. STANDARD RATES.";
        sequence.stages[0].unlockTaskId = "KILL_RATS";
        sequence.stages[0].unlockTaskTitle = "KILL 10 RATS";
        sequence.stages[0].unlockTaskTarget = 10;
        sequence.stages[0].advanceAfterTaskId = "KILL_RATS";
        sequence.stages[1].dialogue = "TEN RATS. IMPRESSIVELY LITERAL.";
        EditorUtility.SetDirty(episode);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureNpcPrefab()
    {
        const string path = "Assets/Prefabs/NPC.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) return;
        var changed = false;
        if (root.GetComponent<BoxCollider2D>() == null)
        {
            root.AddComponent<BoxCollider2D>();
            changed = true;
        }
        if (root.GetComponent<Rigidbody2D>() == null)
        {
            root.AddComponent<Rigidbody2D>();
            changed = true;
        }
        if (root.GetComponent<NPCDialogue>() == null)
        {
            root.AddComponent<NPCDialogue>();
            changed = true;
        }
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void ConfigurePlayerPrefab()
    {
        const string path = "Assets/Prefabs/Player.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) return;
        var changed = false;
        if (root.tag != "Player")
        {
            root.tag = "Player";
            changed = true;
        }
        if (root.GetComponent<PlayerController>() == null)
        {
            root.AddComponent<PlayerController>();
            changed = true;
        }
        if (root.GetComponent<TaskListManager>() == null)
        {
            root.AddComponent<TaskListManager>();
            changed = true;
        }
        if (root.GetComponent<InventoryManager>() == null)
        {
            root.AddComponent<InventoryManager>();
            changed = true;
        }
        if (root.GetComponent<EpisodeManager>() == null)
        {
            root.AddComponent<EpisodeManager>();
            changed = true;
        }
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

}
