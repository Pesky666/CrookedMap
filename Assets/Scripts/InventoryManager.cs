using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class InventoryManager : MonoBehaviour
{
    public enum UseEffect { None, GrantItem }
    [SerializeField] private Font inventoryFont;

    private sealed class InventoryItem
    {
        public string Id;
        public string Name;
        public string Description;
        public Sprite Icon;
        public Texture2D IconTexture;
        public int Quantity;
        public UseEffect Effect;
        public string RewardId;
        public string RewardName;
        public string RewardDescription;
        public Sprite RewardIcon;
    }

    private readonly List<InventoryItem> items = new();
    private int selectedIndex;
    private bool inventoryOpen;
    private PlayerController owner;

    public bool IsOpen => inventoryOpen;

    private void Awake()
    {
        owner = GetComponent<PlayerController>();
    }

    private void Update()
    {
        var slot = owner != null ? owner.PlayerSlot : 1;
        if (PlayerSlotInput.QuestTogglePressed(slot))
        {
            owner?.PlayOneShot(Resources.Load<AudioClip>("SFX/ButtonBeep"), 0.7f);
            Debug.Log($"QUEST INPUT: P{slot} requested MIGHTY QUESTS.", owner);
            TaskListManager.ToggleFromPlayerInput();
            return;
        }
        if (PlayerSlotInput.InventoryTogglePressed(slot))
        {
            if (inventoryOpen) CloseInventory();
            else TryOpenInventory();
            return;
        }

        if (!inventoryOpen) return;
        if (PlayerSlotInput.InventoryCancelPressed(slot))
        {
            CloseInventory();
            return;
        }
        if (items.Count >= 2)
        {
            if (PlayerSlotInput.InventoryLeftPressed(slot)) SelectRelative(-1);
            if (PlayerSlotInput.InventoryRightPressed(slot)) SelectRelative(1);
        }
        if (CanUseSelectedItem() && PlayerSlotInput.AttackPressed(slot)) UseSelectedItem();
    }

    public bool AddItem(string id, string displayName, string description = "", Sprite icon = null, bool stackable = false,
        UseEffect useEffect = UseEffect.None, string rewardId = "", string rewardName = "", string rewardDescription = "", Sprite rewardIcon = null)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        var existing = items.Find(item => string.Equals(item.Id, id, System.StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            if (!stackable) return false;
            existing.Quantity++;
            return true;
        }
        items.Add(new InventoryItem
        {
            Id = id.Trim(),
            Name = string.IsNullOrWhiteSpace(displayName) ? id.Trim() : displayName.Trim(),
            Description = string.IsNullOrWhiteSpace(description)
                ? "NO DESCRIPTION. MYSTERIOUS."
                : description.Trim(),
            Icon = icon,
            IconTexture = icon != null ? null : ResolveKnownItemTexture(id),
            Quantity = 1,
            Effect = useEffect,
            RewardId = rewardId,
            RewardName = rewardName,
            RewardDescription = rewardDescription,
            RewardIcon = rewardIcon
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
        if (items[index].Quantity > 1)
        {
            items[index].Quantity--;
            return true;
        }
        items.RemoveAt(index);
        selectedIndex = items.Count == 0 ? 0 : Mathf.Clamp(selectedIndex, 0, items.Count - 1);
        return true;
    }

    private void SelectRelative(int direction)
    {
        selectedIndex = (selectedIndex + direction + items.Count) % items.Count;
    }

    private bool CanUseSelectedItem()
    {
        return items.Count > 0 && items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)].Effect != UseEffect.None;
    }

    private void UseSelectedItem()
    {
        if (!CanUseSelectedItem()) return;
        var item = items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)];
        if (item.Effect != UseEffect.GrantItem || string.IsNullOrWhiteSpace(item.RewardId)) return;
        if (HasItem(item.RewardId)) return;
        if (!AddItem(item.RewardId, item.RewardName, item.RewardDescription, item.RewardIcon)) return;
        RemoveItem(item.Id);
        var pickup = Resources.Load<AudioClip>("SFX/PickUp");
        owner?.PlayOneShot(pickup, .7f);
    }

    public bool TryOpenInventory()
    {
        if (inventoryOpen) return true;
        if (owner != null && owner.IsInputLocked) return false;
        inventoryOpen = true;
        owner?.SetInputLocked(true);
        return true;
    }

    public void CloseInventory()
    {
        inventoryOpen = false;
        owner?.SetInputLocked(false);
    }

    private void OnDisable()
    {
        if (inventoryOpen) CloseInventory();
    }

    private void OnGUI()
    {
        if (!inventoryOpen) return;
        var playerSlot = owner != null ? owner.PlayerSlot : 1;
        var viewport = MultiplayerCameraController.GetPlayerViewport(playerSlot);
        var pixelViewport = new Rect(
            viewport.x * Screen.width,
            (1f - viewport.y - viewport.height) * Screen.height,
            viewport.width * Screen.width,
            viewport.height * Screen.height);
        var virtualWidth = GameSessionManager.PlayerCount > 1 ? 160f : 320f;
        const float virtualHeight = 180f;
        var scale = Mathf.Min(pixelViewport.width / virtualWidth, pixelViewport.height / virtualHeight);
        var previousMatrix = GUI.matrix;
        var previousAlignment = GUI.skin.label.alignment;
        var previousFontSize = GUI.skin.label.fontSize;
        var previousFont = GUI.skin.label.font;
        var previousColor = GUI.color;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(
                pixelViewport.x + (pixelViewport.width - virtualWidth * scale) / 2f,
                pixelViewport.y + (pixelViewport.height - virtualHeight * scale) / 2f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, virtualWidth, virtualHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        if (inventoryFont != null) GUI.skin.label.font = inventoryFont;
        GUI.skin.label.fontSize = 14;
        var ownerName = owner != null ? owner.name : "PLAYER";
        GUI.Label(new Rect(0, 16, virtualWidth, 24), $"{ownerName}'S ITEMS");

        if (items.Count == 0)
        {
            GUI.skin.label.fontSize = 8;
            GUI.Label(new Rect(0, 76, virtualWidth, 18), "EMPTY");
            GUI.Label(new Rect(0, 148, virtualWidth, 16), "NOTHING. VERY PORTABLE.");
            RestoreGui(previousMatrix, previousAlignment, previousFontSize, previousFont, previousColor);
            return;
        }

        var slotWidth = 38f;
        var gap = 10f;
        var maximumVisible = virtualWidth < 200f ? 3 : 5;
        var visibleCount = Mathf.Min(maximumVisible, items.Count);
        var firstVisible = Mathf.Clamp(selectedIndex - visibleCount / 2, 0, items.Count - visibleCount);
        var rowWidth = visibleCount * slotWidth + (visibleCount - 1) * gap;
        var rowStart = (virtualWidth - rowWidth) * 0.5f;
        for (var slotIndex = 0; slotIndex < visibleCount; slotIndex++)
        {
            var itemIndex = firstVisible + slotIndex;
            var slot = new Rect(rowStart + slotIndex * (slotWidth + gap), 66, slotWidth, 30);
            DrawOutline(slot, itemIndex == selectedIndex ? 2 : 1);
            DrawItemIcon(slot, items[itemIndex]);
        }

        var selected = items[Mathf.Clamp(selectedIndex, 0, items.Count - 1)];
        // Keep item names on one line in both full-screen and split-screen inventories.
        var nameWidth = virtualWidth - 12f;
        GUI.skin.label.fontSize = virtualWidth < 200f ? 8 : 10;
        var nameRect = new Rect((virtualWidth - nameWidth) * 0.5f, 45, nameWidth, 18);
        DrawOutline(nameRect, 1);
        GUI.Label(nameRect, selected.Quantity > 1
            ? $"{selected.Name.ToUpperInvariant()} x{selected.Quantity}"
            : selected.Name.ToUpperInvariant());
        GUI.skin.label.fontSize = 7;
        GUI.Label(new Rect(10, 137, virtualWidth - 20, 28), selected.Description.ToUpperInvariant());
        if (selected.Effect != UseEffect.None)
        {
            var useRect = new Rect((virtualWidth - 58f) * .5f, 105, 58, 16);
            DrawOutline(useRect, 1);
            GUI.Label(useRect, "USE");
            if (Event.current.type == EventType.MouseDown && useRect.Contains(Event.current.mousePosition))
            {
                UseSelectedItem();
                Event.current.Use();
            }
        }
        else if (items.Count > 1) GUI.Label(new Rect(0, 105, virtualWidth, 14), "<  SELECT  >");

        RestoreGui(previousMatrix, previousAlignment, previousFontSize, previousFont, previousColor);
    }

    private static string GetItemMark(InventoryItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Name)) return "?";
        return item.Name.Substring(0, 1).ToUpperInvariant();
    }

    private static void DrawItemIcon(Rect slot, InventoryItem item)
    {
        if (item.Icon == null || item.Icon.texture == null)
        {
            if (item.IconTexture != null)
            {
                var availableTexture = new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height - 8);
                var textureAspect = item.IconTexture.width / Mathf.Max(1f, item.IconTexture.height);
                var textureWidth = Mathf.Min(availableTexture.width, availableTexture.height * textureAspect);
                var textureHeight = Mathf.Min(availableTexture.height, availableTexture.width / Mathf.Max(0.01f, textureAspect));
                var textureDestination = new Rect(
                    availableTexture.center.x - textureWidth * .5f,
                    availableTexture.center.y - textureHeight * .5f,
                    textureWidth,
                    textureHeight);
                GUI.DrawTexture(textureDestination, item.IconTexture, ScaleMode.StretchToFill, true);
                return;
            }
            GUI.skin.label.fontSize = 10;
            GUI.Label(slot, GetItemMark(item));
            return;
        }

        var spriteRect = item.Icon.textureRect;
        var available = new Rect(slot.x + 4, slot.y + 4, slot.width - 8, slot.height - 8);
        var aspect = spriteRect.width / Mathf.Max(1f, spriteRect.height);
        var width = Mathf.Min(available.width, available.height * aspect);
        var height = Mathf.Min(available.height, available.width / Mathf.Max(0.01f, aspect));
        var destination = new Rect(
            available.center.x - width * 0.5f,
            available.center.y - height * 0.5f,
            width,
            height);
        var texture = item.Icon.texture;
        var uv = new Rect(
            spriteRect.x / texture.width,
            spriteRect.y / texture.height,
            spriteRect.width / texture.width,
            spriteRect.height / texture.height);
        GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
    }

    private static Texture2D ResolveKnownItemTexture(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return null;
        var iconName = ToPascalCase(itemId);
        // InventoryIcons is the current authored folder. Inventory is accepted as a
        // clearer alias for future content; old Sprites paths remain a migration fallback.
        return Resources.Load<Texture2D>($"InventoryIcons/{iconName}") ??
               Resources.Load<Texture2D>($"Inventory/{iconName}") ??
               Resources.Load<Texture2D>($"Sprites/{iconName}");
    }

    private static string ToPascalCase(string value)
    {
        var parts = value.Trim().Split('_');
        var result = string.Empty;
        foreach (var part in parts)
        {
            if (string.IsNullOrWhiteSpace(part)) continue;
            result += char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant();
        }
        return result;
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

}
