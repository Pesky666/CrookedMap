using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class UiButtonBeep
{
    private static readonly HashSet<Button> boundButtons = new();
    private static AudioClip clip;
    private static AudioSource source;

    public static void BindAll(AudioSource audioSource)
    {
        source = audioSource;
        clip ??= Resources.Load<AudioClip>("SFX/ButtonBeep");
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (button == null || !boundButtons.Add(button)) continue;
            button.onClick.AddListener(Play);
        }
    }

    private static void Play()
    {
        if (clip != null && source != null) source.PlayOneShot(clip, 0.65f * AudioVolumeSettings.SfxVolume);
    }
}
