using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class InventoryManager : MonoBehaviour
{
    private sealed class InventoryItem
    {
        public string Id;
        public string Name;
    }

    public static InventoryManager Instance { get; private set; }

    private readonly List<InventoryItem> items = new();
    private int selectedIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (items.Count < 2) return;
        if (SelectLeftPressed()) SelectRelative(-1);
        if (SelectRightPressed()) SelectRelative(1);
    }

    public bool AddItem(string id, string displayName)
    {
        if (string.IsNullOrWhiteSpace(id) || HasItem(id)) return false;
        items.Add(new InventoryItem
        {
            Id = id.Trim(),
            Name = string.IsNullOrWhiteSpace(displayName) ? id.Trim() : displayName.Trim()
        });
        selectedIndex = items.Count - 1;
        return true;
    }

    public bool HasItem(string id)
    {
        return !string.IsNullOrWhiteSpace(id) &&
            items.Exists(item => string.Equals(item.Id, id, System.StringComparison.OrdinalIgnoreCase));
    }

    public bool RemoveItem(string id)
    {
        var index = items.FindIndex(item =>
            string.Equals(item.Id, id, System.StringComparison.OrdinalIgnoreCase));
        if (index < 0) return false;
        items.RemoveAt(index);
        selectedIndex = items.Count == 0 ? 0 : Mathf.Clamp(selectedIndex, 0, items.Count - 1);
        return true;
    }

    private void SelectRelative(int direction)
    {
        selectedIndex = (selectedIndex + direction + items.Count) % items.Count;
    }

    private void OnGUI()
    {
        if (items.Count == 0) return;
        var scale = Mathf.Min(Screen.width / 320f, Screen.height / 180f);
        var previousMatrix = GUI.matrix;
        var previousAlignment = GUI.skin.label.alignment;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 320 * scale) / 2f, (Screen.height - 180 * scale) / 2f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        GUI.color = new Color(0.055f, 0.055f, 0.05f);
        GUI.Box(new Rect(206, 8, 106, 22), GUIContent.none);
        GUI.color = Color.white;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        var selected = items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)];
        GUI.Label(new Rect(210, 10, 98, 18), items.Count > 1
            ? $"<  {selected.Name}  >"
            : selected.Name);

        GUI.skin.label.alignment = previousAlignment;
        GUI.matrix = previousMatrix;
    }

    private static bool SelectLeftPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.leftBracketKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.leftShoulder.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.LeftBracket);
#endif
    }

    private static bool SelectRightPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.rightBracketKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.RightBracket);
#endif
    }
}
