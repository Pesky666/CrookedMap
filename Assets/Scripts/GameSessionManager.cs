using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }
    public static int PlayerCount { get; private set; }

    private readonly List<PlayerController> players = new();
    private GameObject titleScreen;
    private AudioSource uiAudioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<GameSessionManager>() != null) return;
        new GameObject("Game Session").AddComponent<GameSessionManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        uiAudioSource = GetComponent<AudioSource>();
        if (uiAudioSource == null) uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.spatialBlend = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        titleScreen = GameObject.Find("TITLE_SCREEN");
        UiButtonBeep.BindAll(uiAudioSource);

        var found = FindObjectsByType<PlayerController>(FindObjectsInactive.Include);
        Array.Sort(found, (left, right) =>
            string.Compare(left.name, right.name, StringComparison.OrdinalIgnoreCase));
        players.AddRange(found);
        foreach (var player in players) player.PrepareForTitleScreen();

        var firstButton = BindButton("1 player Bronch", () => StartGame(1, PlayerCharacter.Bronch));
        BindButton("1 player Pip", () => StartGame(1, PlayerCharacter.Pip));
        BindButton("2 player", () => StartGame(2, PlayerCharacter.Bronch));

        BindOptionalOptionsButtons();
        if (firstButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    private Button BindButton(string objectName, UnityEngine.Events.UnityAction action)
    {
        if (titleScreen == null) return null;
        var target = FindChildRecursive(titleScreen.transform, objectName);
        var button = target != null ? target.GetComponent<Button>() : null;
        if (button != null) button.onClick.AddListener(action);
        else Debug.LogWarning($"TITLE_SCREEN button '{objectName}' was not found.", titleScreen);
        return button;
    }

    private void BindOptionalOptionsButtons()
    {
        var optionsPanel = FindSceneObject("OPTIONS_SCREEN");
        if (optionsPanel == null) return;
        optionsPanel.SetActive(false);

        var options = FindChildRecursive(titleScreen.transform, "Options")?.GetComponent<Button>();
        var back = FindChildRecursive(optionsPanel.transform, "Back")?.GetComponent<Button>();
        if (options != null)
        {
            options.onClick.AddListener(() =>
            {
                optionsPanel.SetActive(true);
                titleScreen.SetActive(false);
                if (back != null && EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(back.gameObject);
            });
        }
        if (back != null)
        {
            back.onClick.AddListener(() =>
            {
                titleScreen.SetActive(true);
                optionsPanel.SetActive(false);
                if (options != null && EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(options.gameObject);
            });
        }
    }

    private void StartGame(int count, PlayerCharacter onePlayerCharacter)
    {
        PlayerCount = count;
        PlayerController bronch = null;
        PlayerController pip = null;
        foreach (var player in players)
        {
            if (player.name.Equals("BRONCH", StringComparison.OrdinalIgnoreCase)) bronch = player;
            else if (player.name.Equals("PIP", StringComparison.OrdinalIgnoreCase)) pip = player;
        }

        if (count == 1)
        {
            var selected = onePlayerCharacter == PlayerCharacter.Bronch ? bronch : pip;
            selected ??= players.Count > 0 ? players[0] : null;
            selected?.ConfigurePlayer(1, onePlayerCharacter);
        }
        else
        {
            bronch?.ConfigurePlayer(1, PlayerCharacter.Bronch);
            pip?.ConfigurePlayer(2, PlayerCharacter.Pip);
            if (bronch != null && pip != null)
                pip.Teleport((Vector2)bronch.transform.position + Vector2.right * 0.8f);
        }

        if (titleScreen != null) titleScreen.SetActive(false);
        MultiplayerCameraController.ConfigureActivePlayers();
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name.Equals(childName, StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var result = FindChildRecursive(child, childName);
            if (result != null) return result;
        }
        return null;
    }

    private static GameObject FindSceneObject(string objectName)
    {
        var transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (var candidate in transforms)
            if (candidate.name.Equals(objectName, StringComparison.OrdinalIgnoreCase))
                return candidate.gameObject;
        return null;
    }
}
