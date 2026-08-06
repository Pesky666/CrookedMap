using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class UiButtonBeep
{
    private static readonly HashSet<Button> boundButtons = new();
    private static AudioClip clip;
    private static AudioSource source;
    private static int lastPlayFrame = -1;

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

    /// <summary>Plays one feedback beep for a UI or keyboard-driven dialogue action.</summary>
    public static void Play()
    {
        // A Unity Button invokes both its normal action and this global listener in
        // the same frame. Debouncing keeps that physical press to one audible beep.
        if (lastPlayFrame == Time.frameCount) return;
        lastPlayFrame = Time.frameCount;
        clip ??= Resources.Load<AudioClip>("SFX/ButtonBeep");
        if (clip != null && source != null) source.PlayOneShot(clip, 0.65f * AudioVolumeSettings.SfxVolume);
    }
}
