using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// RitualX-style persisted Music/SFX slider binding. Assign authored UI Sliders and
/// optional percentage labels; all audio categories update immediately.
/// </summary>
public sealed class AudioVolumePanel : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;

    private void Awake()
    {
        Configure(musicSlider, AudioVolumeSettings.MusicVolume, SetMusic);
        Configure(sfxSlider, AudioVolumeSettings.SfxVolume, SetSfx);
        RefreshLabels();
    }

    private void OnEnable()
    {
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioVolumeSettings.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioVolumeSettings.SfxVolume);
        RefreshLabels();
    }

    private void OnDestroy()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(SetSfx);
    }

    private void Configure(Slider slider, float value, UnityEngine.Events.UnityAction<float> callback)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(callback);
    }

    private void SetMusic(float value)
    {
        AudioVolumeSettings.MusicVolume = value;
        RefreshLabels();
    }

    private void SetSfx(float value)
    {
        AudioVolumeSettings.SfxVolume = value;
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        if (musicValueText != null) musicValueText.text = Mathf.RoundToInt(AudioVolumeSettings.MusicVolume * 100f).ToString("00");
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(AudioVolumeSettings.SfxVolume * 100f).ToString("00");
    }
}

public static class AudioVolumeSettings
{
    private const string MusicKey = "crooked-map-music-volume";
    private const string SfxKey = "crooked-map-sfx-volume";
    private static float musicVolume = -1f;
    private static float sfxVolume = -1f;
    public static event System.Action<float> MusicChanged;

    public static float MusicVolume
    {
        get => Load(ref musicVolume, MusicKey, .55f);
        set
        {
            Save(ref musicVolume, MusicKey, value);
            MusicChanged?.Invoke(musicVolume);
        }
    }

    public static float SfxVolume
    {
        get => Load(ref sfxVolume, SfxKey, .68f);
        set => Save(ref sfxVolume, SfxKey, value);
    }

    private static float Load(ref float cachedValue, string key, float fallback)
    {
        if (cachedValue < 0f) cachedValue = Mathf.Clamp01(PlayerPrefs.GetFloat(key, fallback));
        return cachedValue;
    }

    private static void Save(ref float cachedValue, string key, float value)
    {
        cachedValue = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(key, cachedValue);
        PlayerPrefs.Save();
    }
}
