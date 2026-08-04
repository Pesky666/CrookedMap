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

    private bool paused;

    public static bool IsPaused => instance != null && instance.paused;

    private void Awake()
    {
        instance = this;
        ApplyWhiteBackgroundContrast();
        ApplyViewportLayout();
        if (pauseScreen != null) pauseScreen.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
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

        var resume = FindChild(pauseScreen.transform, "Resume");
        if (resume == null) return;
        foreach (var text in resume.GetComponentsInChildren<TMP_Text>(true)) text.color = resumeTextColor;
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
        SetLayout("PAUSED", new Vector2(0f, 170f), new Vector2(620f, 42f), 24f);
        SetLayout("MUSIC", new Vector2(-235f, 115f), new Vector2(180f, 30f), 16f);
        SetLayout("SFX", new Vector2(-235f, 65f), new Vector2(180f, 30f), 16f);
        SetLayout("Music Slider", new Vector2(70f, 115f), new Vector2(330f, 24f));
        SetLayout("SFX Slider", new Vector2(70f, 65f), new Vector2(330f, 24f));
        SetLayout("Music Value", new Vector2(285f, 115f), new Vector2(70f, 30f), 16f);
        SetLayout("SFX Value", new Vector2(285f, 65f), new Vector2(70f, 30f), 16f);
        SetLayout("BRONCH", new Vector2(-245f, 6f), new Vector2(180f, 26f), 14f);
        SetTextStartingWith("WASD:", new Vector2(55f, -12f), new Vector2(420f, 60f), 9f);
        SetLayout("PIP", new Vector2(-245f, -78f), new Vector2(180f, 26f), 14f);
        SetTextStartingWith("ARROWS:", new Vector2(55f, -96f), new Vector2(420f, 60f), 9f);
        SetTextStartingWith("GAMEPAD:", new Vector2(0f, -150f), new Vector2(620f, 24f), 8f);
        SetLayout("Resume", new Vector2(0f, -205f), new Vector2(180f, 38f));
        var musicLabel = FindChild(pauseScreen.transform, "MUSIC");
        if (musicLabel != null && musicLabel.GetComponent<TMP_Text>() != null)
            musicLabel.name = "Music Label";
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
