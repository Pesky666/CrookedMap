using System;
using System.Collections;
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
    private bool restartQueued;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstallSceneBootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BootstrapForActiveScene();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapForInitialScene()
    {
        BootstrapForActiveScene();
    }

    private static void BootstrapForActiveScene()
    {
        var activeScene = SceneManager.GetActiveScene();
        foreach (var manager in Resources.FindObjectsOfTypeAll<GameSessionManager>())
            if (manager != null && manager.gameObject.scene == activeScene) return;
        new GameObject("Game Session").AddComponent<GameSessionManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // A session belonging to the newly loaded episode must take ownership
            // from any stale DontDestroyOnLoad manager, otherwise the new title
            // buttons never receive their OnClick bindings.
            if (gameObject.scene == SceneManager.GetActiveScene())
            {
                Debug.Log("RUN TRACE: active-scene session replaced stale persistent session.", this);
                Destroy(Instance.gameObject);
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }
        else Instance = this;
        uiAudioSource = GetComponent<AudioSource>();
        if (uiAudioSource == null) uiAudioSource = gameObject.AddComponent<AudioSource>();
        uiAudioSource.playOnAwake = false;
        uiAudioSource.spatialBlend = 0f;
        UiTypographyPolicy.ApplyAll();
        // These authored roots may be saved active while they are being laid out.
        // Hide them before any UI frame can render; Start repeats this after scene setup.
        DialogueUiRegistry.HideAll();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        players.Clear();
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
        // Scene reloads restore serialized state, but title is also explicitly
        // enabled here so no prior run can leave the selection UI unavailable.
        titleScreen.SetActive(true);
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
        GetCanvasQuestManager()?.PrepareForTitleScreen();
        HideQuestUiRoots();
        DialogueUiRegistry.HideAll();
        IrisClosureOverlay.Instance?.Hide();

        ValidatePlayerIdentities();

        if (EventSystem.current == null)
            Debug.LogError(
                $"GAME SESSION SETUP ERROR in scene '{gameObject.scene.name}': no active EventSystem " +
                "was found. Menu buttons cannot receive keyboard/controller selection until one is added.",
                this);

        var firstButton = BindButton("1 player Bronch", () =>
        {
            Debug.Log("PLAY BUTTON: PLAY AS BRAMBLE clicked.", this);
            StartGame(1, PlayerCharacter.Bronch);
        });
        BindButton("1 player Pip", () => StartGame(1, PlayerCharacter.Pip));
        BindButton("2 player", () => StartGame(2, PlayerCharacter.Bronch));

        BindOptionalOptionsButtons();
        UiButtonBeep.BindAll(uiAudioSource);
        if (firstButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }

    }

    /// <summary>Starts a clean run by reloading the current episode scene at its title screen.</summary>
    public void RestartToTitle()
    {
        if (restartQueued) return;
        restartQueued = true;
        // A legacy runtime session can survive in DontDestroyOnLoad and retain old
        // PlayerController references. Bind it to this scene so reload destroys it.
        if (gameObject.scene.name == "DontDestroyOnLoad")
            SceneManager.MoveGameObjectToScene(gameObject, SceneManager.GetActiveScene());
        PlayerCount = 0;
        Time.timeScale = 1f;
        LocationMusicDirector.ResetForNewRun();
        StartCoroutine(ReloadTitleNextFrame());
    }

    private IEnumerator ReloadTitleNextFrame()
    {
        // Let the button/input frame finish before destroying its EventSystem.
        yield return null;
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
        Debug.Log($"RUN TRACE: StartGame entered for {onePlayerCharacter}, count={count}.", this);
        Debug.Log($"QUEST TRACE: title selected {onePlayerCharacter}, player count {count}.", this);
        // QUESTS is authored active in some working scenes. Explicitly reset the
        // Canvas-owned manager before any player can trigger gameplay UI.
        GetCanvasQuestManager()?.PrepareForTitleScreen();
        HideQuestUiRoots();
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

        MultiplayerCameraController.ConfigureActivePlayers();
        // Selection has succeeded at this point. Remove the title immediately so
        // it cannot remain above the transition and make the run appear unstarted.
        if (titleScreen != null) titleScreen.SetActive(false);
        Debug.Log($"RUN TRACE: players configured; title active={titleScreen != null && titleScreen.activeSelf}; iris={(IrisClosureOverlay.Instance != null ? "FOUND" : "NULL")}.", this);
        StartCoroutine(OpenRunThroughIris(count == 1
            ? (onePlayerCharacter == PlayerCharacter.Bronch ? bronch : pip)
            : bronch));
    }

    private IEnumerator OpenRunThroughIris(PlayerController focusPlayer)
    {
        Debug.Log($"RUN TRACE: iris transition started for {focusPlayer.name}, slot={focusPlayer.PlayerSlot}.", this);
        var iris = IrisClosureOverlay.Instance;
        if (iris == null)
        {
            if (titleScreen != null) titleScreen.SetActive(false);
            yield break;
        }

        foreach (var player in players)
            if (player != null && player.IsPlaying) player.SetInputLocked(true);

        var camera = MultiplayerCameraController.GetCameraForPlayer(focusPlayer.PlayerSlot);
        var viewport = MultiplayerCameraController.GetPlayerViewport(focusPlayer.PlayerSlot);
        const float closeSeconds = .28f;
        for (var elapsed = 0f; elapsed < closeSeconds; elapsed += Time.unscaledDeltaTime)
        {
            iris.SetClosure(elapsed / closeSeconds, focusPlayer.transform, camera, viewport);
            yield return null;
        }
        iris.SetClosure(1f, focusPlayer.transform, camera, viewport);
        // Direct authored-root reset is deliberately repeated at the moment the
        // title disappears. It protects the first gameplay frame from UI saved active.
        HideQuestUiRoots();
        const float openSeconds = .55f;
        for (var elapsed = 0f; elapsed < openSeconds; elapsed += Time.unscaledDeltaTime)
        {
            iris.SetClosure(1f - elapsed / openSeconds, focusPlayer.transform, camera, viewport);
            yield return null;
        }
        iris.Hide();
        foreach (var player in players)
            if (player != null && player.IsPlaying) player.SetInputLocked(false);
        Debug.Log("RUN TRACE: iris transition complete; active players unlocked.", this);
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

    private static void HideQuestUiRoots()
    {
        // QUESTS is an inactive-capable child of the authored Canvas. Walking that
        // hierarchy is reliable where global Unity object searches are not.
        foreach (var canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (!canvas.gameObject.scene.IsValid()) continue;
            var quests = FindChildRecursive(canvas.transform, "QUESTS");
            if (quests != null)
            {
                Debug.Log($"QUEST TRACE: Canvas '{canvas.name}' QUESTS active before hide={quests.gameObject.activeSelf}.", canvas);
                quests.gameObject.SetActive(false);
                Debug.Log($"QUEST TRACE: Canvas '{canvas.name}' QUESTS active after hide={quests.gameObject.activeSelf}.", canvas);
            }
            var popup = FindChildRecursive(canvas.transform, "QuestComplete Popup");
            if (popup != null) popup.gameObject.SetActive(false);
        }
    }

    private static TaskListManager GetCanvasQuestManager()
    {
        foreach (var canvas in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (!canvas.gameObject.scene.IsValid()) continue;
            var manager = canvas.GetComponent<TaskListManager>();
            if (manager != null) return manager;
        }
        return null;
    }

}
