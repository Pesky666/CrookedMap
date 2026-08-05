using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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
        titleScreen = FindSceneObject("TITLE_SCREEN");
        if (titleScreen == null)
        {
            Debug.LogError(
                $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': required root GameObject " +
                "'TITLE_SCREEN' was not found. Rename the title root to TITLE_SCREEN or update " +
                "GameSessionManager before shipping this episode.",
                this);
            enabled = false;
            return;
        }
        var found = FindObjectsByType<PlayerController>(FindObjectsInactive.Include);
        Array.Sort(found, (left, right) =>
            string.Compare(left.name, right.name, StringComparison.OrdinalIgnoreCase));
        players.AddRange(found);
        if (players.Count == 0)
        {
            Debug.LogError(
                $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': no PlayerController " +
                "components were found. Add one Bronch/Bramble player and one Pip player.",
                this);
            enabled = false;
            return;
        }
        foreach (var player in players) player.PrepareForTitleScreen();

        ValidatePlayerIdentities();

        if (EventSystem.current == null)
            Debug.LogError(
                $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': no active EventSystem " +
                "was found. Menu buttons cannot receive keyboard/controller selection until one is added.",
                this);

        var firstButton = BindButton("1 player Bronch", () => StartGame(1, PlayerCharacter.Bronch));
        BindButton("1 player Pip", () => StartGame(1, PlayerCharacter.Pip));
        BindButton("2 player", () => StartGame(2, PlayerCharacter.Bronch));

        BindOptionalOptionsButtons();
        UiButtonBeep.BindAll(uiAudioSource);
        if (firstButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    /// <summary>Starts a clean run by reloading the current episode scene at its title screen.</summary>
    public void RestartToTitle()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private Button BindButton(string objectName, UnityEngine.Events.UnityAction action)
    {
        if (titleScreen == null) return null;
        var target = FindChildRecursive(titleScreen.transform, objectName);
        var button = target != null ? target.GetComponent<Button>() : null;
        if (button != null) button.onClick.AddListener(action);
        else Debug.LogError(
            $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': required Button " +
            $"'{objectName}' was not found beneath TITLE_SCREEN. Found buttons: {DescribeButtons()}.",
            titleScreen);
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
        if (!TryResolvePlayer(PlayerCharacter.Bronch, out var bronch) ||
            !TryResolvePlayer(PlayerCharacter.Pip, out var pip))
        {
            Debug.LogError(
                $"GAME SESSION START ABORTED in scene '{gameObject.scene.name}': expected exactly " +
                "one PlayerController authored as Bronch/Bramble and one authored as Pip. " +
                $"Discovered: {DescribePlayers()}.",
                this);
            return;
        }

        PlayerCount = count;

        if (count == 1)
        {
            var selected = onePlayerCharacter == PlayerCharacter.Bronch ? bronch : pip;
            selected.ConfigurePlayer(1, onePlayerCharacter);
            foreach (var player in players)
                if (player != null && player != selected) player.ConfigureAsSinglePlayerNpc();
            PlayerController.SetPlayerPairCollisionIgnored(false);
        }
        else
        {
            bronch.ConfigurePlayer(1, PlayerCharacter.Bronch);
            pip.ConfigurePlayer(2, PlayerCharacter.Pip);
            PlayerController.SetPlayerPairCollisionIgnored(true);
        }

        if (titleScreen != null) titleScreen.SetActive(false);
        MultiplayerCameraController.ConfigureActivePlayers();
    }

    private bool TryResolvePlayer(PlayerCharacter identity, out PlayerController result)
    {
        result = null;
        var matches = 0;
        foreach (var player in players)
        {
            if (player == null || player.AuthoredCharacter != identity) continue;
            result = player;
            matches++;
        }
        return matches == 1;
    }

    private void ValidatePlayerIdentities()
    {
        ValidatePlayerIdentity(PlayerCharacter.Bronch, "Bronch/Bramble");
        ValidatePlayerIdentity(PlayerCharacter.Pip, "Pip");
    }

    private void ValidatePlayerIdentity(PlayerCharacter identity, string displayName)
    {
        var count = 0;
        foreach (var player in players)
            if (player != null && player.AuthoredCharacter == identity) count++;
        if (count == 1) return;

        Debug.LogError(
            $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': expected exactly one " +
            $"PlayerController with Authored Character '{displayName}', but found {count}. " +
            $"Discovered: {DescribePlayers()}. Set Authored Character on the player prefab/Inspector; " +
            "GameObject names may be changed freely.",
            this);
    }

    private string DescribePlayers()
    {
        if (players.Count == 0) return "none";
        var descriptions = new List<string>();
        foreach (var player in players)
        {
            if (player == null) continue;
            descriptions.Add($"'{player.name}' ({player.AuthoredCharacter})");
        }
        return descriptions.Count == 0 ? "none" : string.Join(", ", descriptions);
    }

    private string DescribeButtons()
    {
        if (titleScreen == null) return "TITLE_SCREEN missing";
        var buttons = titleScreen.GetComponentsInChildren<Button>(true);
        if (buttons.Length == 0) return "none";
        var names = new List<string>();
        foreach (var button in buttons) names.Add($"'{button.name}'");
        return string.Join(", ", names);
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
