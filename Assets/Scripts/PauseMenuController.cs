using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>Owns the authored pause overlay and freezes/unfreezes the current session.</summary>
public sealed class PauseMenuController : MonoBehaviour
{
    private static PauseMenuController instance;
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Color resumeTextColor = Color.white;
    private Button quitButton;

    private bool paused;

    public static bool IsPaused => instance != null && instance.paused;

    private void Awake()
    {
        instance = this;
        BuildControlsGrid();
        BuildQuitButton();
        ApplyWhiteBackgroundContrast();
        ApplyViewportLayout();
        UiTypographyPolicy.ApplyAll();
        if (pauseScreen != null) pauseScreen.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void Update()
    {
        if (GameSessionManager.PlayerCount <= 0 || !PausePressed()) return;
        if (paused) Resume();
        else Pause();
    }

    private static bool PausePressed() =>
        PlayerSlotInput.PausePressed(1) || (GameSessionManager.PlayerCount > 1 && PlayerSlotInput.PausePressed(2));

    public void Pause()
    {
        if (paused) return;
        paused = true;
        Time.timeScale = 0f;
        if (pauseScreen != null) pauseScreen.SetActive(true);
        if (resumeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        if (pauseScreen != null) pauseScreen.SetActive(false);
        Time.timeScale = 1f;
    }

    private void OnDisable()
    {
        if (paused) Resume();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ApplyWhiteBackgroundContrast();
        ApplyViewportLayout();
    }
#endif

    public void ApplyWhiteBackgroundContrast()
    {
        if (pauseScreen == null) return;
        foreach (var text in pauseScreen.GetComponentsInChildren<TMP_Text>(true))
            text.color = Color.black;

        SetImageColor("Music Slider", Color.black);
        SetImageColor("SFX Slider", Color.black);
        SetImageColor("Resume", Color.black);
        SetImageColor("Quit", Color.black);

        var resume = FindChild(pauseScreen.transform, "Resume");
        if (resume != null)
            foreach (var text in resume.GetComponentsInChildren<TMP_Text>(true)) text.color = resumeTextColor;
        var quit = FindChild(pauseScreen.transform, "Quit");
        if (quit != null)
            foreach (var text in quit.GetComponentsInChildren<TMP_Text>(true)) text.color = resumeTextColor;
    }

    private void SetImageColor(string childName, Color color)
    {
        var root = FindChild(pauseScreen.transform, childName);
        if (root == null) return;
        foreach (var image in root.GetComponentsInChildren<Image>(true)) image.color = color;
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        if (parent.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var found = FindChild(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    private void ApplyViewportLayout()
    {
        if (pauseScreen == null) return;
        SetLayout("PAUSED", new Vector2(0f, 170f), new Vector2(620f, 42f), UiTypographyPolicy.TitleSize);
        SetLayout("MUSIC", new Vector2(-235f, 115f), new Vector2(180f, 30f), UiTypographyPolicy.BodySize);
        SetLayout("SFX", new Vector2(-235f, 65f), new Vector2(180f, 30f), UiTypographyPolicy.BodySize);
        SetLayout("Music Slider", new Vector2(70f, 115f), new Vector2(330f, 24f));
        SetLayout("SFX Slider", new Vector2(70f, 65f), new Vector2(330f, 24f));
        SetLayout("Music Value", new Vector2(285f, 115f), new Vector2(70f, 30f), UiTypographyPolicy.BodySize);
        SetLayout("SFX Value", new Vector2(285f, 65f), new Vector2(70f, 30f), UiTypographyPolicy.BodySize);
        HideLegacyControlText();
        SetLayout("Resume", new Vector2(0f, -205f), new Vector2(180f, 38f));
        SetLayout("Quit", new Vector2(245f, -205f), new Vector2(140f, 38f));
        var musicLabel = FindChild(pauseScreen.transform, "MUSIC");
        if (musicLabel != null && musicLabel.GetComponent<TMP_Text>() != null)
            musicLabel.name = "Music Label";
    }

    private void BuildQuitButton()
    {
        if (pauseScreen == null) return;
        var existing = FindChild(pauseScreen.transform, "Quit");
        if (existing != null)
        {
            quitButton = existing.GetComponent<Button>();
            return;
        }
        if (resumeButton == null)
        {
            Debug.LogError(
                "PAUSE CONTROLS SETUP ERROR: cannot create the Quit button because Resume Button is not assigned.",
                this);
            return;
        }

        quitButton = Instantiate(resumeButton, pauseScreen.transform);
        quitButton.name = "Quit";
        quitButton.onClick.RemoveAllListeners();
        var label = quitButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = "QUIT";
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildControlsGrid()
    {
        if (pauseScreen == null) return;
        var existingGrid = FindChild(pauseScreen.transform, "Controls Grid");
        if (existingGrid != null) Destroy(existingGrid.gameObject);
        var textTemplate = pauseScreen.GetComponentInChildren<TMP_Text>(true);

        var grid = new GameObject("Controls Grid", typeof(RectTransform));
        grid.layer = pauseScreen.layer;
        grid.transform.SetParent(pauseScreen.transform, false);
        var gridRect = grid.GetComponent<RectTransform>();
        gridRect.anchorMin = gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0f, -52f);
        gridRect.sizeDelta = new Vector2(590f, 190f);

        CreateCharacterColumn(grid.transform, "PIP", PlayerCharacter.Pip, -145f,
            new[] { "ARROWS", "0", "O", "RIGHT CTRL", "RIGHT SHIFT /" }, textTemplate);
        CreateCharacterColumn(grid.transform, "BRAMBLE", PlayerCharacter.Bronch, 145f,
            new[] { "W A S D", "E", "I", "Q", "R / TAB" }, textTemplate);
    }

    private static void CreateCharacterColumn(
        Transform parent,
        string characterName,
        PlayerCharacter character,
        float x,
        string[] bindings,
        TMP_Text template)
    {
        var column = new GameObject(characterName + " Controls", typeof(RectTransform));
        column.layer = parent.gameObject.layer;
        column.transform.SetParent(parent, false);
        var columnRect = column.GetComponent<RectTransform>();
        columnRect.anchorMin = columnRect.anchorMax = new Vector2(0.5f, 0.5f);
        columnRect.anchoredPosition = new Vector2(x, -8f);
        columnRect.sizeDelta = new Vector2(260f, 158f);

        CreatePortrait(column.transform, character, new Vector2(-88f, 96f));
        CreateText(column.transform, "Heading", characterName, template,
            new Vector2(24f, 96f), new Vector2(200f, 34f), 25f, FontStyles.Bold,
            TextAlignmentOptions.Center);
        CreateBorder(column.transform, new Vector2(0f, 79f), new Vector2(260f, 3f));
        CreateBorder(column.transform, new Vector2(0f, -79f), new Vector2(260f, 3f));
        CreateBorder(column.transform, new Vector2(-130f, 0f), new Vector2(3f, 158f));
        CreateBorder(column.transform, new Vector2(130f, 0f), new Vector2(3f, 158f));
        for (var line = 1; line < 5; line++)
            CreateBorder(column.transform, new Vector2(0f, 57f - line * 26f), new Vector2(260f, 1.5f), 0.28f);

        var rowNames = new[] { "MOVE", "ACTION", "INVENTORY", "BACK", "QUESTS" };
        for (var index = 0; index < rowNames.Length; index++)
        {
            var y = 52f - index * 26f;
            CreateText(column.transform, rowNames[index], rowNames[index], template,
                new Vector2(-70f, y), new Vector2(112f, 30f), 15f, FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            CreateText(column.transform, rowNames[index] + " Binding", bindings[index], template,
                new Vector2(62f, y), new Vector2(130f, 30f), 13f, FontStyles.Normal,
                TextAlignmentOptions.MidlineRight);
        }
    }

    private static void CreatePortrait(
        Transform parent,
        PlayerCharacter character,
        Vector2 position)
    {
        Sprite portraitSprite = null;
        var players = FindObjectsByType<PlayerController>(FindObjectsInactive.Include);
        foreach (var player in players)
        {
            if (player.AuthoredCharacter != character) continue;
            foreach (var spriteRenderer in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (spriteRenderer.sprite == null) continue;
                portraitSprite = spriteRenderer.sprite;
                break;
            }
            if (portraitSprite != null) break;
        }

        if (portraitSprite == null)
        {
            Debug.LogError(
                $"PAUSE CONTROLS SETUP ERROR: could not find a sprite for {character}. " +
                "Check that its PlayerController has the correct Authored Character and a SpriteRenderer.");
            return;
        }

        var portrait = new GameObject(
            character + " Portrait",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        portrait.layer = parent.gameObject.layer;
        portrait.transform.SetParent(parent, false);
        var rect = portrait.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(38f, 38f);
        var image = portrait.GetComponent<Image>();
        image.sprite = portraitSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static void CreateBorder(
        Transform parent,
        Vector2 position,
        Vector2 size,
        float alpha = 1f)
    {
        var border = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        border.layer = parent.gameObject.layer;
        border.transform.SetParent(parent, false);
        var rect = border.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = border.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, alpha);
        image.raycastTarget = false;
    }

    private static void CreateText(
        Transform parent,
        string objectName,
        string value,
        TMP_Text template,
        Vector2 position,
        Vector2 size,
        float fontSize,
        FontStyles style,
        TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = textObject.GetComponent<TextMeshProUGUI>();
        if (template != null) text.font = template.font;
        text.text = value;
        text.color = Color.black;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    private void HideLegacyControlText()
    {
        var controlsGrid = FindChild(pauseScreen.transform, "Controls Grid");
        foreach (var text in pauseScreen.GetComponentsInChildren<TMP_Text>(true))
        {
            if (controlsGrid != null && text.transform.IsChildOf(controlsGrid)) continue;
            var value = text.text.Trim();
            if (value.Equals("BRONCH", System.StringComparison.OrdinalIgnoreCase) ||
                value.Equals("PIP", System.StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("WASD:", System.StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("ARROWS:", System.StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("GAMEPAD:", System.StringComparison.OrdinalIgnoreCase))
                text.gameObject.SetActive(false);
        }
    }

    private void SetLayout(string name, Vector2 position, Vector2 size, float fontSize = -1f)
    {
        var transform = FindChild(pauseScreen.transform, name) as RectTransform;
        if (transform == null) return;
        transform.anchoredPosition = position;
        transform.sizeDelta = size;
        if (fontSize < 0f) return;
        var text = transform.GetComponent<TMP_Text>();
        if (text != null) text.fontSize = fontSize;
    }

    private void SetTextStartingWith(string prefix, Vector2 position, Vector2 size, float fontSize)
    {
        foreach (var text in pauseScreen.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!text.text.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) continue;
            var rect = text.rectTransform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            text.fontSize = fontSize;
            return;
        }
    }
}
