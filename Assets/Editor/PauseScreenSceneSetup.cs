using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PauseScreenSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Episode 1.unity";

    [MenuItem("Tools/Crooked Map/Create Pause Screen")]
    public static void CreateOrUpdate()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No authored Canvas was found for PAUSE_SCREEN.");
            return;
        }

        var existing = FindChild(canvas.transform, "PAUSE_SCREEN");
        if (existing != null)
        {
            var existingPauseController = canvas.GetComponent<PauseMenuController>();
            if (existingPauseController != null)
            {
                existingPauseController.ApplyWhiteBackgroundContrast();
                EditorUtility.SetDirty(existingPauseController);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("PAUSE_SCREEN already exists; refreshed its authored contrast.", existing);
            return;
        }

        var screen = CreateUiObject("PAUSE_SCREEN", canvas.transform);
        Stretch(screen);
        var shade = screen.gameObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, .92f);

        var panel = CreateUiObject("Panel", screen.transform);
        panel.sizeDelta = new Vector2(700f, 560f);
        panel.anchoredPosition = Vector2.zero;
        panel.GetComponent<RectTransform>().anchorMin = panel.GetComponent<RectTransform>().anchorMax = new Vector2(.5f, .5f);

        AddText("PAUSED", panel, new Vector2(0f, 220f), new Vector2(620f, 50f), 32, TextAlignmentOptions.Center);
        var musicLabel = AddText("Music Label", panel, new Vector2(-235f, 130f), new Vector2(180f, 34f), 20, TextAlignmentOptions.Left);
        musicLabel.text = "MUSIC";
        var musicSlider = AddSlider("Music Slider", panel, new Vector2(70f, 130f));
        var musicValue = AddText("Music Value", panel, new Vector2(285f, 130f), new Vector2(70f, 34f), 20, TextAlignmentOptions.Right);
        AddText("SFX", panel, new Vector2(-235f, 70f), new Vector2(180f, 34f), 20, TextAlignmentOptions.Left);
        var sfxSlider = AddSlider("SFX Slider", panel, new Vector2(70f, 70f));
        var sfxValue = AddText("SFX Value", panel, new Vector2(285f, 70f), new Vector2(70f, 34f), 20, TextAlignmentOptions.Right);

        AddText("BRONCH", panel, new Vector2(-245f, -10f), new Vector2(180f, 30f), 18, TextAlignmentOptions.Left);
        AddText("WASD: MOVE\nE / SPACE: INTERACT\nI: ITEMS\nESC: PAUSE", panel, new Vector2(55f, -32f), new Vector2(420f, 84f), 14, TextAlignmentOptions.Left);
        AddText("PIP", panel, new Vector2(-245f, -125f), new Vector2(180f, 30f), 18, TextAlignmentOptions.Left);
        AddText("ARROWS: MOVE\nENTER / RIGHT CTRL: INTERACT\nO: ITEMS\nBACKSPACE: PAUSE", panel, new Vector2(55f, -147f), new Vector2(420f, 84f), 14, TextAlignmentOptions.Left);
        AddText("GAMEPAD: STICK / D-PAD MOVE   SOUTH: INTERACT   NORTH: ITEMS   START: PAUSE", panel,
            new Vector2(0f, -215f), new Vector2(620f, 35f), 12, TextAlignmentOptions.Center);
        var resumeButton = AddButton("Resume", panel, "RESUME", new Vector2(0f, -275f));

        var audioPanel = screen.gameObject.AddComponent<AudioVolumePanel>();
        SetReference(audioPanel, "musicSlider", musicSlider);
        SetReference(audioPanel, "sfxSlider", sfxSlider);
        SetReference(audioPanel, "musicValueText", musicValue);
        SetReference(audioPanel, "sfxValueText", sfxValue);

        var pauseController = canvas.GetComponent<PauseMenuController>();
        if (pauseController == null) pauseController = canvas.gameObject.AddComponent<PauseMenuController>();
        SetReference(pauseController, "pauseScreen", screen.gameObject);
        SetReference(pauseController, "resumeButton", resumeButton);
        screen.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static RectTransform CreateUiObject(string objectName, Transform parent)
    {
        var gameObject = new GameObject(objectName, typeof(RectTransform));
        var rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI AddText(string objectName, Transform parent, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var rect = CreateUiObject(objectName, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.text = objectName.EndsWith(" Value") ? "00" : objectName;
        return text;
    }

    private static Slider AddSlider(string objectName, Transform parent, Vector2 position)
    {
        var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sliderObject.name = objectName;
        var rect = sliderObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(330f, 28f);
        return sliderObject.GetComponent<Slider>();
    }

    private static Button AddButton(string objectName, Transform parent, string label, Vector2 position)
    {
        var buttonObject = DefaultControls.CreateButton(new DefaultControls.Resources());
        buttonObject.name = objectName;
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(180f, 42f);
        var legacyLabel = buttonObject.GetComponentInChildren<Text>();
        if (legacyLabel != null) Object.DestroyImmediate(legacyLabel.gameObject);
        var text = AddText("Label", buttonObject.transform, Vector2.zero, new Vector2(170f, 36f), 16, TextAlignmentOptions.Center);
        text.text = label;
        return buttonObject.GetComponent<Button>();
    }

    private static void SetReference(Object target, string propertyName, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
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
}
