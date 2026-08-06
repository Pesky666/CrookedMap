using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared data-driven quest state and the authored MIGHTY QUESTS UI.</summary>
public sealed class TaskListManager : MonoBehaviour
{
    private sealed class TaskEntry
    {
        public string Id;
        public string Title;
        public string Description;
        public string IconKey;
        public int Progress;
        public int Target;
        public bool Complete;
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

    private readonly List<TaskEntry> tasks = new();
    private bool listOpen;
    private Coroutine popupRoutine;
    private readonly List<QuestSlot> questSlots = new();
    private bool pendingQuestReveal;

    public bool IsOpen => listOpen;

    /// <summary>Returns the authored quest UI to its closed title-screen state.</summary>
    public void PrepareForTitleScreen()
    {
        pendingQuestReveal = false;
        listOpen = false;
        ResolveSceneUi();
        if (questsPanel != null) questsPanel.SetActive(false);
        if (questCompletePopup != null) questCompletePopup.SetActive(false);
        SetPlayersLocked(false);
        Debug.Log($"QUEST TRACE: TaskListManager title reset. panel={(questsPanel != null ? questsPanel.activeSelf.ToString() : "NULL")}, popup={(questCompletePopup != null ? questCompletePopup.activeSelf.ToString() : "NULL")}, pending={pendingQuestReveal}.", this);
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
        SetPlayersLocked(false);
        listOpen = false;
    }

    private void Update()
    {
        if (pendingQuestReveal && !IsDialogueOpen())
        {
            pendingQuestReveal = false;
            OpenQuestScreen();
        }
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

    public bool UnlockTask(string id, string title, int target = 1, string description = null, string iconKey = null)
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
            Complete = false
        });
        Debug.Log($"QUEST UNLOCKED: {id} | title='{title}' | icon='{tasks[^1].IconKey}' | description='{tasks[^1].Description}'", this);
        RefreshQuestUi();
        pendingQuestReveal = true;
        return true;
    }

    public bool AddProgress(string id, int amount = 1)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete || amount <= 0) return false;
        task.Progress = Mathf.Min(task.Target, task.Progress + amount);
        if (task.Progress >= task.Target) CompleteTask(task.Id);
        else RefreshQuestUi();
        return true;
    }

    public bool CompleteTask(string id)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete) return false;
        task.Progress = task.Target;
        task.Complete = true;
        RefreshQuestUi();
        ShowQuestComplete(task);
        return true;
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
                slot.Description.text = task.Complete ? $"COMPLETE\n{task.Description}" : task.Description + progress;
            }
            SetIcon(slot.Icon, slot.IconRaw, task.IconKey);
        }
    }

    private void ShowQuestComplete(TaskEntry task)
    {
        ResolveSceneUi();
        if (questCompletePopup == null) return;
        if (popupRoutine != null) StopCoroutine(popupRoutine);
        SetIcon(questCompleteIcon, questCompleteIconRaw, task.IconKey);
        questCompletePopup.SetActive(true);
        popupRoutine = StartCoroutine(HidePopupAfterDelay());
    }

    private void OpenQuestScreen()
    {
        if (questsPanel == null) return;
        Debug.Log($"QUEST TRACE: OpenQuestScreen requested. panel active before={questsPanel.activeSelf}, pending={pendingQuestReveal}.", this);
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
