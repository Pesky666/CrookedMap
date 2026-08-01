using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class InventoryManager : MonoBehaviour
{
    [SerializeField] private Font inventoryFont;

    private sealed class InventoryItem
    {
        public string Id;
        public string Name;
        public string Description;
    }

    public static InventoryManager Instance { get; private set; }

    private readonly List<InventoryItem> items = new();
    private int selectedIndex;
    private bool inventoryOpen;

    public bool IsOpen => inventoryOpen;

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
        if (TogglePressed())
        {
            if (inventoryOpen) CloseInventory();
            else if (PlayerController.Instance == null || !PlayerController.Instance.IsInputLocked) OpenInventory();
            return;
        }

        if (!inventoryOpen) return;
        if (CancelPressed())
        {
            CloseInventory();
            return;
        }
        if (items.Count < 2) return;
        if (SelectLeftPressed()) SelectRelative(-1);
        if (SelectRightPressed()) SelectRelative(1);
    }

    public bool AddItem(string id, string displayName, string description = "")
    {
        if (string.IsNullOrWhiteSpace(id) || HasItem(id)) return false;
        items.Add(new InventoryItem
        {
            Id = id.Trim(),
            Name = string.IsNullOrWhiteSpace(displayName) ? id.Trim() : displayName.Trim(),
            Description = string.IsNullOrWhiteSpace(description)
                ? "NO DESCRIPTION. MYSTERIOUS."
                : description.Trim()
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

    private void OpenInventory()
    {
        inventoryOpen = true;
        PlayerController.Instance?.SetInputLocked(true);
    }

    private void CloseInventory()
    {
        inventoryOpen = false;
        PlayerController.Instance?.SetInputLocked(false);
    }

    private void OnDisable()
    {
        if (inventoryOpen) CloseInventory();
    }

    private void OnGUI()
    {
        if (!inventoryOpen) return;
        var scale = Mathf.Min(Screen.width / 320f, Screen.height / 180f);
        var previousMatrix = GUI.matrix;
        var previousAlignment = GUI.skin.label.alignment;
        var previousFontSize = GUI.skin.label.fontSize;
        var previousFont = GUI.skin.label.font;
        var previousColor = GUI.color;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 320 * scale) / 2f, (Screen.height - 180 * scale) / 2f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, 320, 180), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        if (inventoryFont != null) GUI.skin.label.font = inventoryFont;
        GUI.skin.label.fontSize = 14;
        GUI.Label(new Rect(0, 16, 320, 24), "ITEMS");

        if (items.Count == 0)
        {
            GUI.skin.label.fontSize = 8;
            GUI.Label(new Rect(0, 76, 320, 18), "EMPTY");
            GUI.Label(new Rect(0, 148, 320, 16), "NOTHING. VERY PORTABLE.");
            RestoreGui(previousMatrix, previousAlignment, previousFontSize, previousFont, previousColor);
            return;
        }

        var slotWidth = 38f;
        var gap = 10f;
        var visibleCount = Mathf.Min(5, items.Count);
        var firstVisible = Mathf.Clamp(selectedIndex - visibleCount / 2, 0, items.Count - visibleCount);
        var rowWidth = visibleCount * slotWidth + (visibleCount - 1) * gap;
        var rowStart = (320f - rowWidth) * 0.5f;
        for (var slotIndex = 0; slotIndex < visibleCount; slotIndex++)
        {
            var itemIndex = firstVisible + slotIndex;
            var slot = new Rect(rowStart + slotIndex * (slotWidth + gap), 66, slotWidth, 30);
            DrawOutline(slot, itemIndex == selectedIndex ? 2 : 1);
            GUI.skin.label.fontSize = 10;
            GUI.Label(slot, GetItemMark(items[itemIndex]));
        }

        var selected = items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)];
        GUI.skin.label.fontSize = 10;
        var nameRect = new Rect(96, 45, 128, 18);
        DrawOutline(nameRect, 1);
        GUI.Label(nameRect, selected.Name.ToUpperInvariant());
        GUI.skin.label.fontSize = 7;
        GUI.Label(new Rect(30, 125, 260, 32), selected.Description.ToUpperInvariant());
        if (items.Count > 1) GUI.Label(new Rect(0, 101, 320, 14), "<  SELECT  >");

        RestoreGui(previousMatrix, previousAlignment, previousFontSize, previousFont, previousColor);
    }

    private static string GetItemMark(InventoryItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Name)) return "?";
        return item.Name.Substring(0, 1).ToUpperInvariant();
    }

    private static void DrawOutline(Rect rect, int thickness)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
    }

    private static void RestoreGui(
        Matrix4x4 matrix,
        TextAnchor alignment,
        int fontSize,
        Font font,
        Color color)
    {
        GUI.skin.label.alignment = alignment;
        GUI.skin.label.fontSize = fontSize;
        GUI.skin.label.font = font;
        GUI.color = color;
        GUI.matrix = matrix;
    }

    private static bool TogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.I);
#endif
    }

    private static bool CancelPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private static bool SelectLeftPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null &&
                (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame ||
                 Keyboard.current.leftBracketKey.wasPressedThisFrame)) ||
            (Gamepad.current != null &&
                (Gamepad.current.dpad.left.wasPressedThisFrame || Gamepad.current.leftShoulder.wasPressedThisFrame));
#else
        return Input.GetKeyDown(KeyCode.LeftBracket);
#endif
    }

    private static bool SelectRightPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return (Keyboard.current != null &&
                (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame ||
                 Keyboard.current.rightBracketKey.wasPressedThisFrame)) ||
            (Gamepad.current != null &&
                (Gamepad.current.dpad.right.wasPressedThisFrame || Gamepad.current.rightShoulder.wasPressedThisFrame));
#else
        return Input.GetKeyDown(KeyCode.RightBracket);
#endif
    }
}
