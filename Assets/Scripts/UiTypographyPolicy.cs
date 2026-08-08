using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The project's two allowed TMP UI sizes.</summary>
public static class UiTypographyPolicy
{
    public const float TitleSize = 32f;
    public const float BodySize = 16f;
    public const float ButtonSize = 8f;
    public const float SoloDialogueSize = 20f;

    public static void ApplyAll()
    {
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)) Apply(text);
    }

    public static void Apply(TMP_Text text)
    {
        if (text == null) return;
        // CoinCount is deliberately authored to fit the compact player HUD. Its
        // size is not part of the general title/body/button typography policy.
        if (text.name.Trim().Equals("CoinCount", System.StringComparison.OrdinalIgnoreCase)) return;
        var button = text.GetComponentInParent<Button>(true);
        // Both restart controls are authored UI. Never overwrite their Inspector
        // typography when the global policy is reapplied.
        if (button != null && IsAuthoredRestartButton(button)) return;
        text.enableAutoSizing = false;
        text.fontSize = button != null
            ? IsLargeActionButton(button) ? BodySize : ButtonSize
            : IsTitle(text) ? TitleSize : BodySize;
    }

    private static bool IsTitle(TMP_Text text)
    {
        var name = text.name.Trim();
        var value = text.text.Trim();
        return name.Contains("title", System.StringComparison.OrdinalIgnoreCase) ||
               name.Contains("header", System.StringComparison.OrdinalIgnoreCase) ||
               value.Equals("MIGHTY QUESTS", System.StringComparison.OrdinalIgnoreCase) ||
               value.Equals("PAUSED", System.StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLargeActionButton(Button button)
    {
        var name = button.name.Trim();
        return name.Equals("Resume", System.StringComparison.OrdinalIgnoreCase) ||
               name.Equals("Quit", System.StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAuthoredRestartButton(Button button)
    {
        var name = button.name.Trim();
        return name.Equals("RESTART_DEAD", System.StringComparison.OrdinalIgnoreCase) ||
               name.Equals("RestartButton", System.StringComparison.OrdinalIgnoreCase);
    }
}
