using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class TaskListManager : MonoBehaviour
{
    private sealed class TaskEntry
    {
        public string Id;
        public string Title;
        public int Progress;
        public int Target;
        public bool Complete;
    }

    public static TaskListManager Instance { get; private set; }

    [Header("Scene UI")]
    [SerializeField] private GameObject taskListPanel;
    [SerializeField] private TMP_Text taskListText;

    private readonly List<TaskEntry> tasks = new();
    private PlayerController player;
    private bool listOpen;

    public bool IsOpen => listOpen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        player = GetComponent<PlayerController>();
    }

    private void Start()
    {
        ResolveSceneUi();
        if (taskListPanel != null) taskListPanel.SetActive(false);
        RefreshTaskText();
    }

    private void Update()
    {
        if (!TogglePressed()) return;
        if (!listOpen && player != null && player.IsInputLocked) return;
        if (taskListPanel == null) ResolveSceneUi();
        if (taskListPanel == null) return;
        listOpen = !listOpen;
        taskListPanel.SetActive(listOpen);
        if (player != null) player.SetInputLocked(listOpen);
    }

    public bool UnlockTask(string id, string title, int target = 1)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title)) return false;
        if (tasks.Exists(task => task.Id == id)) return false;
        tasks.Add(new TaskEntry
        {
            Id = id,
            Title = title,
            Progress = 0,
            Target = Mathf.Max(1, target),
            Complete = false
        });
        RefreshTaskText();
        return true;
    }

    public bool AddProgress(string id, int amount = 1)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete || amount <= 0) return false;
        task.Progress = Mathf.Min(task.Target, task.Progress + amount);
        task.Complete = task.Progress >= task.Target;
        RefreshTaskText();
        return true;
    }

    public bool CompleteTask(string id)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        if (task == null || task.Complete) return false;
        task.Progress = task.Target;
        task.Complete = true;
        RefreshTaskText();
        return true;
    }

    public bool IsTaskComplete(string id)
    {
        var task = tasks.Find(candidate => candidate.Id == id);
        return task != null && task.Complete;
    }

    private void ResolveSceneUi()
    {
        if (taskListPanel == null)
        {
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            foreach (var canvas in canvases)
            {
                var candidate = FindChildRecursive(canvas.transform, "TaskList");
                if (candidate == null) continue;
                taskListPanel = candidate.gameObject;
                break;
            }
        }

        if (taskListPanel == null || taskListText != null) return;
        var labels = taskListPanel.GetComponentsInChildren<TMP_Text>(true);
        foreach (var label in labels)
        {
            if (label.name.Equals("TaskList", System.StringComparison.OrdinalIgnoreCase))
            {
                taskListText = label;
                return;
            }
        }
    }

    private void RefreshTaskText()
    {
        if (taskListText == null) ResolveSceneUi();
        if (taskListText == null) return;
        if (tasks.Count == 0)
        {
            taskListText.text = "NO TASKS";
            return;
        }

        var text = new StringBuilder();
        foreach (var task in tasks)
        {
            if (text.Length > 0) text.AppendLine();
            text.Append(task.Title);
            if (task.Target > 1)
            {
                text.AppendLine();
                text.Append(task.Progress);
                text.Append(" / ");
                text.Append(task.Target);
            }
        }
        taskListText.text = text.ToString();
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name == childName) return parent;
        foreach (Transform child in parent)
        {
            var match = FindChildRecursive(child, childName);
            if (match != null) return match;
        }
        return null;
    }

    private static bool TogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboardPressed = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        var gamepadPressed = Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame;
        return keyboardPressed || gamepadPressed;
#else
        return Input.GetKeyDown(KeyCode.Tab);
#endif
    }
}
