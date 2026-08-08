using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared data-driven quest state and the authored MIGHTY QUESTS UI.</summary>
public sealed class TaskListManager : MonoBehaviour
{
    public enum RewardKind { None, Gold, Item }

    private sealed class TaskEntry
    {
        public string Id;
        public string Title;
        public string Description;
        public string IconKey;
        public int Progress;
        public int Target;
        public bool Complete;
        public bool TurnedIn;
        public RewardKind Reward;
        public int GoldReward;
        public string RewardItemId;
        public string RewardItemName;
        public string RewardItemDescription;
        public Sprite RewardItemIcon;
        public bool RewardGranted;
    }

    private sealed class QuestSlot
    {
        public GameObject Root;
        public TMP_Text Name;
        public Image Icon;
        public RawImage IconRaw;
        public TMP_Text Description;
    }

    public static TaskListManager Instance { get; private set; }

    /// <summary>Called by active player inventory input.</summary>
    public static void ToggleFromPlayerInput()
    {
        if (Instance != null) Instance.ToggleQuestScreen();
        else Debug.LogError("QUEST UI: TaskListManager is missing from Canvas. Run Tools > Crooked Map > Connect Authored Quest UI, then save.");
    }

    [Header("Authored MIGHTY QUESTS UI")]
    [SerializeField] private GameObject questsPanel;

    [Header("Authored completion popup")]
    [SerializeField] private GameObject questCompletePopup;
    [Min(0.1f), SerializeField] private float questCompletePopupSeconds = 3f;

    private Image questCompleteIcon;
    private RawImage questCompleteIconRaw;
    private TMP_Text questMessage;
    private AudioSource questAudioSource;
    private AudioClip coinPickupClip;

    private readonly List<TaskEntry> tasks = new();
    private bool listOpen;
    private Coroutine popupRoutine;
    private Coroutine newQuestPopupRoutine;
    private readonly Queue<TaskEntry> pendingNewQuestPopups = new();
    private readonly List<QuestSlot> questSlots = new();

    public bool IsOpen => listOpen;

    /// <summary>Returns the authored quest UI to its closed title-screen state.</summary>
    public void PrepareForTitleScreen()
    {
        pendingNewQuestPopups.Clear();
        if (newQuestPopupRoutine != null) StopCoroutine(newQuestPopupRoutine);
        newQuestPopupRoutine = null;
        listOpen = false;
        ResolveSceneUi();
        if (questsPanel != null) questsPanel.SetActive(false);
        if (questCompletePopup != null) questCompletePopup.SetActive(false);
        SetPlayersLocked(false);
        Debug.Log($"QUEST TRACE: TaskListManager title reset. panel={(questsPanel != null ? questsPanel.activeSelf.ToString() : "NULL")}, popup={(questCompletePopup != null ? questCompletePopup.activeSelf.ToString() : "NULL")}.", this);
    }

    /// <summary>Editor setup only: assigns the authored scene UI through Inspector-serialised fields.</summary>
    public void ConfigureAuthoredUi(GameObject panel, GameObject popup)
    {
        questsPanel = panel;
        questCompletePopup = popup;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // The authored Canvas instance owns the real scene UI references. A
            // stale runtime-created manager (from an older play session) has none;
            // replace it rather than discarding the authoritative scene component.
            if (GetComponent<Canvas>() != null)
            {
                Debug.Log("QUEST TRACE: Canvas TaskListManager replaced a stale runtime duplicate.", this);
                Destroy(Instance);
                Instance = this;
            }
            else
            {
                Destroy(this);
                return;
            }
        }
        else Instance = this;
        questAudioSource = GetComponent<AudioSource>();
        if (questAudioSource == null) questAudioSource = gameObject.AddComponent<AudioSource>();
        questAudioSource.playOnAwake = false;
        questAudioSource.spatialBlend = 0f;
        questAudioSource.ignoreListenerPause = true;
        ResolveSceneUi();
        if (questsPanel != null) questsPanel.SetActive(false);
        if (questCompletePopup != null) questCompletePopup.SetActive(false);
    }

    private void Start()
    {
        ResolveSceneUi();
        RefreshQuestUi();
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
        pendingNewQuestPopups.Clear();
        newQuestPopupRoutine = null;
        SetPlayersLocked(false);
        listOpen = false;
    }

    public void ToggleQuestScreen()
    {
        if (questsPanel == null) ResolveSceneUi();
        if (questsPanel == null)
        {
            Debug.LogWarning("QUEST UI: no scene root named QUESTS could be resolved.", this);
            return;
        }
        if (listOpen) CloseQuestScreen();
        else OpenQuestScreen();
        Debug.Log($"QUEST UI: {(listOpen ? "opened" : "closed")} MIGHTY QUESTS; {tasks.Count} quest(s) unlocked.", this);
        if (listOpen) RefreshQuestUi();
    }

    public bool UnlockTask(string id, string title, int target = 1, string description = null, string iconKey = null,
        RewardKind reward = RewardKind.None, int goldReward = 0, string rewardItemId = null,
        string rewardItemName = null, string rewardItemDescription = null, Sprite rewardItemIcon = null)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) return false;
        if (tasks.Exists(task => task.Id == id)) return false;
        tasks.Add(new TaskEntry
        {
            Id = id,
            Title = title,
            Description = string.IsNullOrWhiteSpace(description) ? title : description,
            IconKey = string.IsNullOrWhiteSpace(iconKey) ? IconKeyFromTaskId(id) : iconKey,
            Progress = 0,
            Target = Mathf.Max(1, target),
            Complete = false,
            Reward = reward,
            GoldReward = Mathf.Max(0, goldReward),
            RewardItemId = rewardItemId,
            RewardItemName = rewardItemName,
            RewardItemDescription = rewardItemDescription,
            RewardItemIcon = rewardItemIcon
        });
        Debug.Log($"QUEST UNLOCKED: {id} | title='{title}' | icon='{tasks[^1].IconKey}' | description='{tasks[^1].Description}'", this);
        RefreshQuestUi();
        QueueNewQuestPopup(tasks[^1]);
        return true;
    }

    private void QueueNewQuestPopup(TaskEntry task)
    {
        pendingNewQuestPopups.Enqueue(task);
        if (newQuestPopupRoutine == null)
            newQuestPopupRoutine = StartCoroutine(ShowNewQuestPopupsAfterDialogue());
    }

    private IEnumerator ShowNewQuestPopupsAfterDialogue()
    {
        while (pendingNewQuestPopups.Count > 0)
        {
            // UnlockTask can run immediately before BeginConversation activates the
            // authored Dialogue panel, so always allow that UI one frame to open.
            yield return null;
            while (IsDialogueOpen()) yield return null;

            var task = pendingNewQuestPopups.Dequeue();
            // A task can be unlocked and immediately satisfied by the same hand-in.
            // In that case its completion notification supersedes NEW QUEST.
            if (task.Complete) continue;
            ShowQuestPopup(task, "NEW QUEST");
            PlayQuestUnlockedSound();
            while (popupRoutine != null) yield return null;
        }
        newQuestPopupRoutine = null;
    }

    public bool AddProgress(string id, int amount = 1, PlayerController completingPlayer = null)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete || amount <= 0) return false;
        task.Progress = Mathf.Min(task.Target, task.Progress + amount);
        if (task.Progress >= task.Target) CompleteTask(task.Id, completingPlayer);
        else RefreshQuestUi();
        return true;
    }

    public bool CompleteTask(string id, PlayerController completingPlayer = null)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete) return false;
        task.Progress = task.Target;
        task.Complete = true;
        RefreshQuestUi();
        return true;
    }

    /// <summary>Finalises an objective when the player reports back to its quest giver.</summary>
    public bool TurnInTask(string id, PlayerController completingPlayer = null)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.TurnedIn) return false;
        task.Progress = task.Target;
        task.Complete = true;
        task.TurnedIn = true;
        GrantReward(task, completingPlayer);
        RefreshQuestUi();
        ShowQuestPopup(task, "QUEST COMPLETE");
        return true;
    }

    private void GrantReward(TaskEntry task, PlayerController player)
    {
        if (task.RewardGranted || task.Reward == RewardKind.None) return;
        if (player == null)
        {
            foreach (var candidate in PlayerController.Instances)
            {
                if (candidate == null || !candidate.IsPlaying) continue;
                player = candidate;
                break;
            }
        }
        if (player == null)
        {
            Debug.LogWarning($"QUEST REWARD: no active player could receive the reward for '{task.Id}'.");
            return;
        }

        var granted = false;
        if (task.Reward == RewardKind.Gold && task.GoldReward > 0)
        {
            player.AddGold(task.GoldReward);
            granted = true;
        }
        else if (task.Reward == RewardKind.Item && player.Inventory != null &&
                 !string.IsNullOrWhiteSpace(task.RewardItemId))
        {
            granted = player.Inventory.AddItem(task.RewardItemId, task.RewardItemName,
                task.RewardItemDescription, task.RewardItemIcon, stackable: true);
        }

        if (!granted) return;
        task.RewardGranted = true;
        PlayQuestRewardSound();
        Debug.Log($"QUEST REWARD: P{player.PlayerSlot} received {DescribeReward(task)} for '{task.Id}'.");
    }

    private void PlayQuestRewardSound()
    {
        coinPickupClip ??= Resources.Load<AudioClip>("SFX/CoinPickup");
        if (coinPickupClip == null)
        {
            Debug.LogWarning("QUEST REWARD: Resources/SFX/CoinPickup could not be loaded.", this);
            return;
        }
        if (questAudioSource == null)
        {
            questAudioSource = gameObject.AddComponent<AudioSource>();
            questAudioSource.playOnAwake = false;
            questAudioSource.spatialBlend = 0f;
            questAudioSource.ignoreListenerPause = true;
        }
        questAudioSource.PlayOneShot(coinPickupClip, AudioVolumeSettings.SfxVolume);
    }

    private static void PlayQuestUnlockedSound()
    {
        var warp = Resources.Load<AudioClip>("SFX/Warp");
        foreach (var player in PlayerController.Instances)
        {
            if (player == null || !player.IsPlaying) continue;
            player.PlayOneShot(warp, .7f);
            return;
        }
        if (warp != null) AudioSource.PlayClipAtPoint(warp, Vector3.zero, .7f * AudioVolumeSettings.SfxVolume);
    }

    private static string DescribeReward(TaskEntry task)
    {
        return task.Reward == RewardKind.Gold
            ? $"{task.GoldReward} gold"
            : string.IsNullOrWhiteSpace(task.RewardItemName) ? task.RewardItemId : task.RewardItemName;
    }

    public bool IsTaskComplete(string id)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        return task != null && task.Complete;
    }

    private void ResolveSceneUi()
    {
        if (questsPanel == null || questCompletePopup == null) return;
        questCompleteIcon ??= FindChildRecursive(questCompletePopup != null ? questCompletePopup.transform : null, "QuestIcon")?.GetComponent<Image>();
        questCompleteIconRaw ??= FindChildRecursive(questCompletePopup != null ? questCompletePopup.transform : null, "QuestIcon")?.GetComponent<RawImage>();
        questMessage ??= FindChildRecursive(questCompletePopup != null ? questCompletePopup.transform : null, "QuestMessage")?.GetComponent<TMP_Text>();
        ResolveQuestSlots();
    }

    private void RefreshQuestUi()
    {
        ResolveSceneUi();
        for (var index = 0; index < questSlots.Count && index < tasks.Count; index++)
        {
            var slot = questSlots[index];
            var task = tasks[index];
            if (slot.Name != null) slot.Name.text = task.Title;
            if (slot.Description != null)
            {
            var progress = task.Target > 1 ? $"\n{task.Progress} / {task.Target}" : string.Empty;
                slot.Description.text = task.TurnedIn
                    ? $"COMPLETE\n{task.Description}"
                    : task.Complete ? $"OBJECTIVE COMPLETE\nRETURN TO QUEST GIVER" : task.Description + progress;
            }
            SetIcon(slot.Icon, slot.IconRaw, task.TurnedIn ? "QuestComplete" : task.IconKey);
        }
        ApplySplitQuestTypography();
    }

    private void ApplySplitQuestTypography()
    {
        if (questsPanel == null || GameSessionManager.PlayerCount < 2) return;
        // The authored three-card layout shares a half-screen in co-op. Make every
        // label readable at that scale, while preserving the one-player authored UI.
        foreach (var text in questsPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = Color.black;
            UiTypographyPolicy.Apply(text);
        }
    }

    private void ShowQuestPopup(TaskEntry task, string message)
    {
        ResolveSceneUi();
        if (questCompletePopup == null) return;
        if (popupRoutine != null) StopCoroutine(popupRoutine);
        SetIcon(questCompleteIcon, questCompleteIconRaw, task.IconKey);
        if (questMessage != null) questMessage.text = message;
        questCompletePopup.SetActive(true);
        popupRoutine = StartCoroutine(HidePopupAfterDelay());
    }

    private void OpenQuestScreen()
    {
        if (questsPanel == null) return;
        Debug.Log($"QUEST TRACE: OpenQuestScreen requested. panel active before={questsPanel.activeSelf}.", this);
        PlayerController.ClearAllLocationBanners();
        listOpen = true;
        questsPanel.SetActive(true);
        SetPlayersLocked(true);
        RefreshQuestUi();
    }

    private void CloseQuestScreen()
    {
        listOpen = false;
        if (questsPanel != null) questsPanel.SetActive(false);
        SetPlayersLocked(false);
    }

    private IEnumerator HidePopupAfterDelay()
    {
        yield return new WaitForSecondsRealtime(questCompletePopupSeconds);
        if (questCompletePopup != null) questCompletePopup.SetActive(false);
        popupRoutine = null;
    }

    private static void SetIcon(Image image, RawImage rawImage, string iconKey)
    {
        var sprite = LoadQuestIcon(iconKey);
        if (image != null)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }
        if (rawImage != null)
        {
            rawImage.texture = sprite != null ? sprite.texture : null;
            rawImage.enabled = sprite != null;
        }
    }

    private static Sprite LoadQuestIcon(string iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey)) return null;
        var direct = Resources.Load<Sprite>($"QuestIcons/{iconKey}");
        if (direct != null) return direct;
        var sprites = Resources.LoadAll<Sprite>($"QuestIcons/{iconKey}");
        return sprites.Length > 0 ? sprites[0] : null;
    }

    private static string IconKeyFromTaskId(string id)
    {
        var parts = id.Trim().Split(new[] { '_', '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var key = string.Empty;
        foreach (var part in parts)
            key += char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant();
        return key;
    }

    private void ResolveQuestSlots()
    {
        if (questsPanel == null || questSlots.Count > 0) return;
        var roots = new List<Transform>();
        foreach (Transform child in questsPanel.transform)
            if (child.name.StartsWith("QUEST_LOCKED_TEMPLATE", StringComparison.OrdinalIgnoreCase)) roots.Add(child);
        roots.Sort((left, right) =>
            left.GetComponent<RectTransform>().anchoredPosition.x.CompareTo(right.GetComponent<RectTransform>().anchoredPosition.x));
        foreach (var root in roots)
        {
            var slot = new QuestSlot { Root = root.gameObject };
            slot.Name = FindChildRecursive(root, "QuestName")?.GetComponent<TMP_Text>();
            slot.Icon = FindChildRecursive(root, "QuestIcon")?.GetComponent<Image>();
            slot.IconRaw = FindChildRecursive(root, "QuestIcon")?.GetComponent<RawImage>();
            slot.Description = FindChildRecursive(root, "QuestDescription")?.GetComponent<TMP_Text>();
            questSlots.Add(slot);
        }
    }


    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null) return null;
        if (parent.name.Trim().Equals(childName, StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var match = FindChildRecursive(child, childName);
            if (match != null) return match;
        }
        return null;
    }

    private static bool IsDialogueOpen()
    {
        var dialogue = GameObject.Find("Dialogue");
        return dialogue != null && dialogue.activeInHierarchy;
    }

    private static bool AnyPlayerLocked()
    {
        foreach (var player in PlayerController.Instances)
            if (player != null && player.IsPlaying && player.IsInputLocked) return true;
        return false;
    }

    private static void SetPlayersLocked(bool locked)
    {
        foreach (var player in PlayerController.Instances)
            if (player != null && player.IsPlaying) player.SetInputLocked(locked);
    }
}
