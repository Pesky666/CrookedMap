using UnityEngine;
using TMPro;

/// <summary>Resolves authored dialogue panels without creating UI at runtime.</summary>
public static class DialogueUiRegistry
{
    public static GameObject ResolvePanel(int playerSlot)
    {
        var splitViewport = UsesSplitViewport(playerSlot);
        var panelName = splitViewport
            ? playerSlot == 2 ? "Dialogue_P2" : "Dialogue_P1"
            : "Dialogue";
        var panel = FindRoot(panelName);
        if (panel != null)
        {
            ApplyDialogueTypography(panel, splitViewport);
            if (splitViewport) ApplySplitLayout(panel);
        }
        return panel;
    }

    public static void HideAll()
    {
        foreach (var name in new[] { "Dialogue", "Dialogue_P1", "Dialogue_P2" })
        {
            var panel = FindRoot(name);
            if (panel != null) panel.SetActive(false);
        }
    }

    private static GameObject FindRoot(string name)
    {
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            foreach (Transform child in canvas.transform)
                if (child.name.Trim().Equals(name, System.StringComparison.OrdinalIgnoreCase)) return child.gameObject;
        }
        return null;
    }

    private static void ApplySplitLayout(GameObject panel)
    {
        // A Screen Space - Camera Canvas scales against its half-width viewport.
        // Keep split dialogue compact like the one-player presentation rather than
        // allowing the duplicated stretch panel to occupy most of a player view.
        if (panel.transform is RectTransform panelRect && panelRect.parent is RectTransform parentRect)
        {
            const float splitHeight = 180f;
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0f);
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, splitHeight);
            // RectTransform pivots at its centre, so the centre needs the bottom
            // margin plus half the panel height; otherwise the lower half clips.
            panelRect.anchoredPosition = new Vector2(0f, 18f + splitHeight * .5f);
        }

        foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!text.gameObject.name.Equals("Dialogue Text", System.StringComparison.OrdinalIgnoreCase)) continue;
            text.color = Color.black;
            ApplyDialogueBody(text, true);
            // The nested split Canvas inherits the half-width parent UI scale. Keep
            // the Body token at 16, but compensate its presentation transform so it
            // is visibly 16 pixels rather than an unreadable half-sized glyph.
            text.rectTransform.localScale = new Vector3(2f, 2f, 1f);
            // Scale from a centred half-size source rect: the final 2x text bounds
            // then match the dialogue panel rather than spilling beyond its edges.
            text.rectTransform.anchorMin = new Vector2(.25f, .25f);
            text.rectTransform.anchorMax = new Vector2(.75f, .75f);
            text.rectTransform.anchoredPosition = Vector2.zero;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.margin = new Vector4(16f, 8f, 64f, 8f);
        }
    }

    private static void ApplyDialogueTypography(GameObject panel, bool splitViewport)
    {
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!text.gameObject.name.Trim().Equals("Dialogue Text", System.StringComparison.OrdinalIgnoreCase)) continue;
            text.color = Color.black;
            ApplyDialogueBody(text, splitViewport);
            if (!splitViewport)
            {
                // Solo uses its own calibrated presentation scale. It is intentionally
                // larger than the earlier half-scale correction, which made Body 16
                // unreadable on the full-screen Canvas.
                text.rectTransform.localScale = new Vector3(.75f, .75f, 1f);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.anchoredPosition = Vector2.zero;
                text.rectTransform.sizeDelta = Vector2.zero;
                text.margin = new Vector4(16f, 8f, 64f, 8f);
            }
        }
    }

    private static void ApplyDialogueBody(TMP_Text text, bool splitViewport)
    {
        text.enableAutoSizing = false;
        text.fontSize = splitViewport ? UiTypographyPolicy.BodySize : UiTypographyPolicy.SoloDialogueSize;
    }

    private static bool UsesSplitViewport(int playerSlot)
    {
        if (GameSessionManager.PlayerCount < 2) return false;
        PlayerController first = null;
        PlayerController second = null;
        foreach (var player in PlayerController.Instances)
        {
            if (player == null || !player.IsPlaying) continue;
            if (first == null) first = player;
            else
            {
                second = player;
                break;
            }
        }
        // Dialogue follows the game location rule, not a camera frame that may be
        // one update behind a room transition or temporary UI split.
        return first != null && second != null &&
            !string.Equals(first.CurrentLocationId, second.CurrentLocationId, System.StringComparison.OrdinalIgnoreCase);
    }
}
