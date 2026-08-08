using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class PlayerController : MonoBehaviour
{
    public static IReadOnlyList<PlayerController> Instances => instances;
    private static readonly List<PlayerController> instances = new();

    [Header("Movement")]
    [Tooltip("Stable scene/prefab identity used by GameSessionManager. This does not depend on the GameObject name.")]
    [SerializeField] private PlayerCharacter authoredCharacter = PlayerCharacter.Bronch;
    [SerializeField] private float moveSpeed = 3.4f;

    [Header("Combat")]
    [SerializeField] private int maximumHealth = 3;
    [SerializeField] private float attackDistance = 0.85f;
    [SerializeField] private float attackRadius = 0.48f;
    [SerializeField] private float attackActiveTime = 0.14f;
    [SerializeField] private float swordGoneTime = 0.08f;
    [SerializeField, Min(0f)] private float swordLungeDistance = 0.3f;
    [SerializeField] private float recoveryTime = 0.06f;
    [SerializeField] private float contactInvulnerability = 0.8f;
    [Tooltip("Maximum centre-to-centre distance at which an Enemy collision can cause contact damage.")]
    [SerializeField, Min(0.01f)] private float enemyContactDamageRange = 1.1f;
    [SerializeField, Min(0f)] private float enemyContactKnockbackDistance = 0.18f;
    [SerializeField] private float restartDelay = 1f;
    [Header("Scene UI")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private Font locationBannerFont;

    private static readonly Color Paper = new(0.94f, 0.92f, 0.82f);
    private const float LocationBannerDurationSeconds = 2.5f;
    private static readonly HashSet<Transform> collectedCoins = new();
    private SpriteRenderer bodyRenderer;
    private Rigidbody2D body;
    private CircleCollider2D playerCollider;
    private SpriteRenderer swordRenderer;
    public Sprite idleSprite;
    public Sprite walkA;
    public Sprite walkB;
    private Sprite swordSprite;
    private Sprite swordGoneSprite;
    [Header("Fishing")]
    [SerializeField] private Sprite fishingSprite;
    private AudioClip swordSwipeClip;
    private Vector3 swordStartLocalPosition;
    private Vector3 swordStartLocalScale;
    private bool swordStartFlipX;
    private readonly Image[] heartImages = new Image[3];
    private readonly Sprite[] fullHeartSprites = new Sprite[3];
    private readonly Dictionary<Graphic, Coroutine> hudFeedbackRoutines = new();
    private readonly Dictionary<Graphic, Vector3> hudBaseScales = new();
    private readonly Dictionary<Graphic, Color> hudBaseColors = new();
    private Sprite heartEmptySprite;
    private TMP_Text goldText;
    private AudioClip coinPickupClip;
    private AudioClip damageClip;
    private AudioSource pickupAudioSource;
    private PlayerCharacter? hudCharacter;
    private Vector2 facing = Vector2.down;
    private Vector2 spawnPosition;
    private float attackEndsAt;
    private float swordGoneEndsAt;
    private float nextAttackAt;
    private float invulnerableUntil;
    private float actionHeldSince;
    private bool actionHeld;
    private bool inputLocked;
    private bool suppressAttackUntilRelease;
    private bool dead;
    private bool deathRestartReady;
    private Button deathRestartButton;
    private bool fishingPresentationActive;
    private bool fishingPresentationFlipX;
    private bool fishingPromptVisible;
    private Sprite fishingPromptSprite;
    private float restartAllowedAt;
    private int currentHealth;
    private int gold;
    private float armWrestleStrength = 1f;
    private Vector2 desiredMovement;
    private int playerSlot = 1;
    private PlayerCharacter character = PlayerCharacter.Bronch;
    private string currentLocationId = "default";
    private bool gameplayReady = true;
    private string locationBannerText;
    private float locationBannerUntil;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public int Gold => gold;
    public float ArmWrestleStrength => armWrestleStrength;
    public Vector2 Facing => facing;
    public bool IsAttacking => Time.time < swordGoneEndsAt;
    public bool IsInputLocked => inputLocked;
    public int PlayerSlot => playerSlot;
    public PlayerCharacter Character => character;
    public PlayerCharacter AuthoredCharacter => authoredCharacter;
    public string CurrentLocationId => currentLocationId;
    public InventoryManager Inventory => GetComponent<InventoryManager>();
    public bool IsPlaying => gameplayReady;
    public bool CanAcceptInput => gameplayReady && !inputLocked && !suppressAttackUntilRelease;
    public string LocationBannerText => locationBannerText;
    public float LocationBannerDuration => LocationBannerDurationSeconds;
    public bool IsLocationBannerVisible =>
        gameplayReady && !PauseMenuController.IsPaused && !(TaskListManager.Instance?.IsOpen ?? false) &&
        !string.IsNullOrWhiteSpace(locationBannerText) && Time.unscaledTime < locationBannerUntil;

    private void Awake()
    {
        if (!instances.Contains(this)) instances.Add(this);
        character = authoredCharacter;

        //idleSprite = Resources.Load<Sprite>("Sprites/Player_base");
        //walkA = Resources.Load<Sprite>("Sprites/Player_walk_1");
        //walkB = Resources.Load<Sprite>("Sprites/Player_walk_2");
        swordGoneSprite = Resources.Load<Sprite>("Sprites/SwordGone");
        fishingPromptSprite = Resources.Load<Sprite>("Sprites/Fish") ??
                              Resources.Load<Sprite>("QuestIcons/TROUT") ??
                              Resources.Load<Sprite>("Sprites/fishingFloat");
        bodyRenderer = GetComponent<SpriteRenderer>();
        bodyRenderer.sprite = idleSprite;
        bodyRenderer.color = Paper;
        bodyRenderer.sortingOrder = 20;

        playerCollider = GetComponent<CircleCollider2D>();
        playerCollider.radius = 0.32f;
        playerCollider.isTrigger = false;

        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        pickupAudioSource = GetComponent<AudioSource>();
        if (pickupAudioSource == null) pickupAudioSource = gameObject.AddComponent<AudioSource>();
        pickupAudioSource.playOnAwake = false;
        pickupAudioSource.spatialBlend = 0f;
        pickupAudioSource.volume = 0.55f;

        ResolveSword();
        IgnoreOtherPlayerCollisions();
        currentHealth = maximumHealth;
        spawnPosition = transform.position;
    }

    private void OnDestroy()
    {
        instances.Remove(this);
    }

    private void IgnoreOtherPlayerCollisions()
    {
        var ownColliders = GetComponentsInChildren<Collider2D>(true);
        foreach (var other in instances)
        {
            if (other == null || other == this) continue;
            var otherColliders = other.GetComponentsInChildren<Collider2D>(true);
            foreach (var ownCollider in ownColliders)
            foreach (var otherCollider in otherColliders)
            {
                if (ownCollider == null || otherCollider == null) continue;
                Physics2D.IgnoreCollision(ownCollider, otherCollider, true);
            }
        }
    }

    public static void SetPlayerPairCollisionIgnored(bool ignored)
    {
        for (var firstIndex = 0; firstIndex < instances.Count; firstIndex++)
        {
            var first = instances[firstIndex];
            if (first == null) continue;
            var firstColliders = first.GetComponentsInChildren<Collider2D>(true);
            for (var secondIndex = firstIndex + 1; secondIndex < instances.Count; secondIndex++)
            {
                var second = instances[secondIndex];
                if (second == null) continue;
                var secondColliders = second.GetComponentsInChildren<Collider2D>(true);
                foreach (var firstCollider in firstColliders)
                foreach (var secondCollider in secondColliders)
                {
                    if (firstCollider == null || secondCollider == null) continue;
                    Physics2D.IgnoreCollision(firstCollider, secondCollider, ignored);
                }
            }
        }
    }

    private void Start()
    {
        ResolveDeathUi();
        if (deathPanel != null) deathPanel.SetActive(false);
        ResolveHud();
        RefreshHud();
    }

    private void Update()
    {
        UpdateLocationBannerExpiry(Time.unscaledTime);
        if (!gameplayReady) return;
        if (dead)
        {
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = idleSprite;
            if (deathRestartReady && Time.time >= restartAllowedAt && PlayerSlotInput.RestartPressed(playerSlot)) RestartAfterDeath();
            return;
        }

        UpdateAttackPresentation();

        if (inputLocked)
        {
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = fishingPresentationActive && fishingSprite != null ? fishingSprite : idleSprite;
            actionHeld = false;
            return;
        }

        if (suppressAttackUntilRelease)
        {
            // Title/menu selection is performed with the same control as Attack. The
            // Input System's one-frame release event can occur while the UI is being
            // hidden. This guard suppresses only an accidental attack; it must never
            // suppress movement. Poll the held state so a missed release event cannot
            // leave Player 1 stuck after choosing two-player mode.
            if (!ActionIsHeld()) suppressAttackUntilRelease = false;
        }

        if (!suppressAttackUntilRelease && ActionPressed() && FishingSpot.TryHandleAction(this))
        {
            desiredMovement = Vector2.zero;
            return;
        }

        if (!suppressAttackUntilRelease && ActionPressed() && Time.time >= nextAttackAt)
        {
            actionHeld = true;
            actionHeldSince = Time.time;
            desiredMovement = Vector2.zero;
        }

        if (actionHeld)
        {
            desiredMovement = Vector2.zero;
            if (ActionReleased())
            {
                actionHeld = false;
                Attack(Time.time - actionHeldSince);
            }
            return;
        }

        if (Time.time < nextAttackAt)
        {
            desiredMovement = Vector2.zero;
            return;
        }

        var movement = PlayerSlotInput.ReadMovement(playerSlot);
        var direction = Mathf.Abs(movement.x) > Mathf.Abs(movement.y)
            ? new Vector2(Mathf.Sign(movement.x), 0)
            : Mathf.Abs(movement.y) > 0 ? new Vector2(0, Mathf.Sign(movement.y)) : Vector2.zero;

        if (direction != Vector2.zero) facing = direction;
        desiredMovement = direction;

        if (bodyRenderer != null && fishingPresentationActive && fishingSprite != null)
        {
            bodyRenderer.sprite = fishingSprite;
            bodyRenderer.flipX = fishingPresentationFlipX;
        }
        else if (bodyRenderer != null && walkA != null)
        {
            bodyRenderer.sprite = direction == Vector2.zero
                ? idleSprite
                : (Mathf.FloorToInt(Time.time * 7f) & 1) == 0 ? walkA : walkB;
            if (direction.x != 0) bodyRenderer.flipX = direction.x < 0;
        }

    }

    private void FixedUpdate()
    {
        if (!gameplayReady || body == null) return;
        var target = body.position + desiredMovement * (moveSpeed * Time.fixedDeltaTime);
        body.MovePosition(target);
    }

    public void SetSpawnPoint(Vector2 position)
    {
        spawnPosition = position;
    }

    public void ConfigurePlayer(int slot, PlayerCharacter selectedCharacter)
    {
        playerSlot = Mathf.Max(1, slot);
        character = selectedCharacter;
        gameplayReady = true;
        inputLocked = false;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        if (body != null) body.bodyType = RigidbodyType2D.Dynamic;
        var inventory = GetComponent<InventoryManager>();
        if (inventory != null) inventory.enabled = true;
        ResolveHud();
        RefreshHud();
        suppressAttackUntilRelease = ActionIsHeld();
        if (TryResolveCurrentLocation(out var location))
        {
            ShowLocationArrival(location.DisplayName);
            LocationMusicDirector.PlayTheme(location.ThemeTune);
        }
    }

    public void PrepareForTitleScreen()
    {
        gameplayReady = false;
        inputLocked = false;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        ClearLocationBanner();
        if (swordRenderer != null) swordRenderer.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }
        var inventory = GetComponent<InventoryManager>();
        if (inventory != null) inventory.enabled = false;
    }

    public void ConfigureAsSinglePlayerNpc()
    {
        gameplayReady = false;
        inputLocked = false;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }
        var inventory = GetComponent<InventoryManager>();
        if (inventory != null) inventory.enabled = false;
    }

    public void SetLocation(string locationId)
    {
        var nextLocationId = string.IsNullOrWhiteSpace(locationId) ? "default" : locationId.Trim();
        var changed = !currentLocationId.Equals(nextLocationId, System.StringComparison.OrdinalIgnoreCase);
        currentLocationId = nextLocationId;
        if (!changed || !gameplayReady) return;
        var bannerName = PlayerLocationVolume.TryGet(currentLocationId, out var location)
            ? location.DisplayName
            : PlayerLocationVolume.FormatDisplayName(currentLocationId);
        ShowLocationArrival(bannerName);
        if (location != null)
        {
            LocationMusicDirector.PlayTheme(location.ThemeTune);
            location.ShowFirstEntryDialogue();
        }
    }

    private bool TryResolveCurrentLocation(out PlayerLocationVolume location)
    {
        if (PlayerLocationVolume.TryGet(currentLocationId, out location)) return true;
        var position = body != null ? body.position : (Vector2)transform.position;
        if (!PlayerLocationVolume.TryFindContaining(position, out location) &&
            !PlayerLocationVolume.TryFindClosest(position, out location)) return false;
        currentLocationId = location.LocationId;
        return true;
    }

    private void ShowLocationArrival(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName)) return;
        locationBannerText = displayName.Trim();
        if (locationBannerUntil <= Time.unscaledTime)
            locationBannerUntil = Time.unscaledTime + LocationBannerDurationSeconds;
    }

    private void ClearLocationBanner()
    {
        locationBannerText = null;
        locationBannerUntil = 0f;
    }

    public static void ClearAllLocationBanners()
    {
        foreach (var player in instances)
            if (player != null) player.ClearLocationBanner();
    }

    private void UpdateLocationBannerExpiry(float unscaledNow)
    {
        if (locationBannerUntil > 0f && unscaledNow >= locationBannerUntil)
            ClearLocationBanner();
    }

    public void SetInputLocked(bool locked)
    {
        inputLocked = locked;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        if (!locked) suppressAttackUntilRelease = ActionIsHeld();
    }

    public void SetFishingPresentation(bool active, bool flipX = false)
    {
        fishingPresentationActive = active;
        fishingPresentationFlipX = flipX;
        if (bodyRenderer == null) return;
        bodyRenderer.sprite = active && fishingSprite != null ? fishingSprite : idleSprite;
        if (active) bodyRenderer.flipX = fishingPresentationFlipX;
    }

    public void SetFishingPromptVisible(bool visible)
    {
        fishingPromptVisible = visible;
    }

    public void Teleport(Vector2 position)
    {
        desiredMovement = Vector2.zero;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = position;
        }

        transform.position = position;
        Physics2D.SyncTransforms();
    }

    public void TakeDamage(int amount)
    {
        if (dead || amount <= 0 || Time.time < invulnerableUntil) return;
        var previousHealth = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        RefreshHearts();
        damageClip ??= Resources.Load<AudioClip>("SFX/Hit6");
        PlayOneShot(damageClip, .7f);
        StartCoroutine(FlashDamage());
        for (var heartIndex = currentHealth; heartIndex < previousHealth && heartIndex < heartImages.Length; heartIndex++)
            TriggerHudFeedback(heartImages[heartIndex], new Color(1f, .2f, .2f, 1f));
        invulnerableUntil = Time.time + contactInvulnerability;
        if (currentHealth > 0) return;
        Die();
    }

    private IEnumerator FlashDamage()
    {
        if (bodyRenderer == null) yield break;
        var normal = Paper;
        for (var flash = 0; flash < 3; flash++)
        {
            bodyRenderer.color = new Color(1f, .25f, .25f, 1f);
            yield return new WaitForSecondsRealtime(.055f);
            bodyRenderer.color = normal;
            yield return new WaitForSecondsRealtime(.055f);
        }
    }

    private void TriggerHudFeedback(Graphic graphic, Color flashColor)
    {
        if (graphic == null) return;
        if (!hudBaseScales.TryGetValue(graphic, out var baseScale))
        {
            baseScale = graphic.rectTransform.localScale;
            hudBaseScales[graphic] = baseScale;
            hudBaseColors[graphic] = graphic.color;
        }
        if (hudFeedbackRoutines.TryGetValue(graphic, out var running) && running != null)
            StopCoroutine(running);
        graphic.rectTransform.localScale = baseScale;
        graphic.color = hudBaseColors[graphic];
        hudFeedbackRoutines[graphic] = StartCoroutine(FlashAndPulseHudValue(graphic, flashColor));
    }

    private IEnumerator FlashAndPulseHudValue(Graphic graphic, Color flashColor)
    {
        if (graphic == null) yield break;
        var baseScale = hudBaseScales[graphic];
        var baseColor = hudBaseColors[graphic];
        const float duration = .24f;
        for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (graphic == null) yield break;
            var progress = elapsed / duration;
            var pulse = Mathf.Sin(progress * Mathf.PI);
            var flash = Mathf.PingPong(progress * 4f, 1f);
            graphic.rectTransform.localScale = baseScale * Mathf.Lerp(1f, 1.35f, pulse);
            graphic.color = Color.Lerp(baseColor, flashColor, flash);
            yield return null;
        }
        if (graphic == null) yield break;
        graphic.rectTransform.localScale = baseScale;
        graphic.color = baseColor;
        hudFeedbackRoutines.Remove(graphic);
    }

    private void Die()
    {
        LocationMusicDirector.PlayEnding();
        dead = true;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        restartAllowedAt = Time.time + restartDelay;
        deathRestartReady = false;
        swordRenderer.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
        ResolveDeathUi();
        if (deathPanel != null) deathPanel.SetActive(false);
        StartCoroutine(ShowDeathIris());
    }

    private IEnumerator ShowDeathIris()
    {
        var iris = IrisClosureOverlay.Instance;
        if (iris == null)
        {
            ShowDeathRestartButton();
            deathRestartReady = true;
            yield break;
        }

        var camera = MultiplayerCameraController.GetCameraForPlayer(playerSlot);
        const float closeSeconds = 1.2f;
        iris.SetClosure(0f, transform, camera);
        yield return null;
        for (var elapsed = 0f; elapsed < closeSeconds; elapsed += Time.unscaledDeltaTime)
        {
            iris.SetClosure(Mathf.Lerp(0f, .9f, elapsed / closeSeconds), transform, camera);
            yield return null;
        }
        iris.SetClosure(.9f, transform, camera);
        ShowDeathRestartButton();
        deathRestartReady = true;
    }

    private void ShowDeathRestartButton()
    {
        if (deathRestartButton == null)
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                var ui = FindChildRecursive(canvas.transform, "UI");
                var candidate = FindChildRecursive(ui != null ? ui : canvas.transform, "RESTART_DEAD");
                if (candidate == null) continue;
                deathRestartButton = candidate.GetComponent<Button>();
                if (deathRestartButton == null) continue;
                deathRestartButton.onClick.AddListener(RestartAfterDeath);
                break;
            }
        }
        if (deathRestartButton == null) return;
        deathRestartButton.gameObject.SetActive(true);
    }

    private void RestartAfterDeath()
    {
        // Death ends the whole run. Do not respawn at this scene's gameplay spawn;
        // reload through the title flow so player selection and music begin cleanly.
        GameSessionManager.Instance?.RestartToTitle();
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        gold += amount;
        RefreshGold();
        TriggerHudFeedback(goldText, new Color(1f, .8f, .1f, 1f));
    }

    public bool SpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (gold < amount) return false;
        gold -= amount;
        RefreshGold();
        TriggerHudFeedback(goldText, new Color(1f, .8f, .1f, 1f));
        return true;
    }

    public void WeakenArmWrestleStrength(float amount)
    {
        armWrestleStrength = Mathf.Max(0.25f, armWrestleStrength - Mathf.Max(0f, amount));
    }

    public void PlayOneShot(AudioClip clip, float volume = 1f)
    {
        if (clip != null) pickupAudioSource?.PlayOneShot(clip, volume * AudioVolumeSettings.SfxVolume);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCollectCoin(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryReceiveEnemyContactDamage(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollectCoin(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryReceiveEnemyContactDamage(other);
    }

    private void TryReceiveEnemyContactDamage(Collider2D enemyCollider)
    {
        if (enemyCollider == null || !enemyCollider.CompareTag("Enemy")) return;
        var enemy = enemyCollider.GetComponentInParent<EnemyBehaviour>();
        if (enemy == null) return;
        var maximumDistanceSquared = enemyContactDamageRange * enemyContactDamageRange;
        if (((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude > maximumDistanceSquared)
            return;
        var healthBeforeHit = currentHealth;
        TakeDamage(1);
        if (dead || currentHealth >= healthBeforeHit || body == null || enemyContactKnockbackDistance <= 0f) return;
        var away = (Vector2)transform.position - (Vector2)enemy.transform.position;
        if (away.sqrMagnitude < .0001f) away = -facing;
        body.position += away.normalized * enemyContactKnockbackDistance;
        Physics2D.SyncTransforms();
    }

    private void ResolveDeathUi()
    {
        if (deathPanel != null) return;
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var canvas in canvases)
        {
            var candidate = FindChildRecursive(canvas.transform, "Death");
            if (candidate == null) continue;
            deathPanel = candidate.gameObject;
            return;
        }
    }

    private void TryCollectCoin(Collider2D collider)
    {
        if (!gameplayReady || collider == null) return;
        var coin = FindNamedParent(collider.transform, "COIN");
        if (coin == null) return;
        if (!collectedCoins.Add(coin)) return;
        AddGold(1);
        PlayCoinPickupSound();
        Destroy(coin.gameObject);
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name.Equals(childName, System.StringComparison.OrdinalIgnoreCase)) return parent;
        foreach (Transform child in parent)
        {
            var match = FindChildRecursive(child, childName);
            if (match != null) return match;
        }
        return null;
    }

    private static Transform FindNamedParent(Transform transform, string objectName)
    {
        while (transform != null)
        {
            if (transform.name.Equals(objectName, System.StringComparison.OrdinalIgnoreCase)) return transform;
            transform = transform.parent;
        }
        return null;
    }

    private void ResolveHud()
    {
        if (hudCharacter != character)
        {
            for (var i = 0; i < heartImages.Length; i++)
            {
                heartImages[i] = null;
                fullHeartSprites[i] = null;
            }
            goldText = null;
            hudCharacter = character;
        }
        var heartPrefix = character == PlayerCharacter.Bronch ? "Bronch_Heart_" : "Pip_Heart_";
        for (var i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null) continue;
            var number = i + 1;
            var heart = FindSceneObject(heartPrefix + number) ??
                        (character == PlayerCharacter.Pip ? FindSceneObject("Heart_" + number) : null);
            if (heart == null) continue;
            heartImages[i] = heart.GetComponent<Image>();
            if (heartImages[i] != null) fullHeartSprites[i] = heartImages[i].sprite;
        }

        heartEmptySprite ??= Resources.Load<Sprite>("UI/HeartEmpty");
        if (goldText == null)
        {
            foreach (var heart in heartImages)
            {
                if (heart == null) continue;
                for (var parent = heart.transform.parent; parent != null && goldText == null; parent = parent.parent)
                {
                    var coinCount = FindChildRecursive(parent, "CoinCount");
                    if (coinCount != null) goldText = coinCount.GetComponent<TMP_Text>();
                }
            }
        }
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (var transform in FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (transform.name.Equals(objectName, System.StringComparison.OrdinalIgnoreCase)) return transform.gameObject;
        return null;
    }

    private void RefreshHud()
    {
        RefreshHearts();
        RefreshGold();
    }

    private void RefreshHearts()
    {
        for (var i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;
            heartImages[i].sprite = i < currentHealth ? fullHeartSprites[i] : heartEmptySprite;
        }
    }

    private void RefreshGold()
    {
        if (goldText != null) goldText.text = gold.ToString();
    }

    public void PlayCoinPickupSound()
    {
        coinPickupClip ??= Resources.Load<AudioClip>("SFX/CoinPickup");
        PlayOneShot(coinPickupClip);
    }

    private void Attack(float heldFor)
    {
        attackEndsAt = Time.time + attackActiveTime;
        swordGoneEndsAt = attackEndsAt + swordGoneTime;
        nextAttackAt = swordGoneEndsAt + recoveryTime;
        swordRenderer.sprite = swordSprite;
        swordRenderer.enabled = true;
        swordSwipeClip ??= Resources.Load<AudioClip>("SFX/SwordSwipe");
        PlayOneShot(swordSwipeClip, .7f);

        var hitPoint = (Vector2)transform.position + facing * attackDistance;
        var hits = Physics2D.OverlapCircleAll(hitPoint, attackRadius);
        var damaged = new HashSet<GameObject>();
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Enemy") && !hit.CompareTag("Grass")) continue;
            var receiver = hit.attachedRigidbody != null ? hit.attachedRigidbody.gameObject : hit.gameObject;
            if (!damaged.Add(receiver)) continue;
            receiver.SendMessage("TakeDamage", 1, SendMessageOptions.DontRequireReceiver);
        }
    }

    private void UpdateAttackPresentation()
    {
        if (Time.time < attackEndsAt)
        {
            swordRenderer.sprite = swordSprite;
            swordRenderer.enabled = true;
            var attackStartedAt = attackEndsAt - attackActiveTime;
            var progress = Mathf.InverseLerp(attackStartedAt, attackEndsAt, Time.time);
            PositionSword(progress);
            return;
        }
        if (Time.time < swordGoneEndsAt)
        {
            swordRenderer.sprite = swordGoneSprite;
            swordRenderer.enabled = true;
            PositionSword(1f);
            return;
        }
        swordRenderer.enabled = false;
        swordRenderer.transform.localPosition = swordStartLocalPosition;
    }

    private void ResolveSword()
    {
        if (swordRenderer == null)
        {
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!renderer.gameObject.name.Equals("Sword", System.StringComparison.OrdinalIgnoreCase)) continue;
                swordRenderer = renderer;
                break;
            }
        }
        if (swordRenderer == null)
        {
            Debug.LogWarning($"{name} needs an authored SpriteRenderer child named Sword.", this);
            return;
        }
        if (swordSprite == null) swordSprite = swordRenderer.sprite;
        swordRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
        swordRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
        swordStartLocalPosition = swordRenderer.transform.localPosition;
        swordStartLocalScale = swordRenderer.transform.localScale;
        swordStartFlipX = swordRenderer.flipX;
        swordRenderer.enabled = false;
    }

    private void PositionSword(float lungeProgress)
    {
        var angle = facing == Vector2.right ? 0f
            : facing == Vector2.up ? 90f
            : facing == Vector2.left ? 0f
            : -90f;
        swordRenderer.transform.localRotation = Quaternion.Euler(0, 0, angle);
        swordRenderer.flipX = swordStartFlipX;
        var scale = swordStartLocalScale;
        scale.x = Mathf.Abs(scale.x) * (facing == Vector2.left ? -1f : 1f) *
            (swordStartLocalScale.x < 0f ? -1f : 1f);
        swordRenderer.transform.localScale = scale;
        var startPosition = swordStartLocalPosition;
        if (facing == Vector2.left) startPosition.x = -startPosition.x;
        if (facing == Vector2.up) startPosition.y = -startPosition.y;
        swordRenderer.transform.localPosition = startPosition + (Vector3)(facing * swordLungeDistance * lungeProgress);
    }

    private void OnGUI()
    {
        if (!gameplayReady) return;
        DrawFishingPrompt();
        DrawLocationBanner();
    }

    private void DrawFishingPrompt()
    {
        if (!fishingPromptVisible || fishingPromptSprite == null || fishingPromptSprite.texture == null) return;
        var camera = MultiplayerCameraController.GetCameraForPlayer(playerSlot);
        if (camera == null) return;
        var screenPosition = camera.WorldToScreenPoint(transform.position + Vector3.up * 0.8f);
        if (screenPosition.z < 0f) return;
        const float size = 20f;
        var destination = new Rect(screenPosition.x - size * .5f, Screen.height - screenPosition.y - size, size, size);
        var texture = fishingPromptSprite.texture;
        var spriteRect = fishingPromptSprite.textureRect;
        var uv = new Rect(spriteRect.x / texture.width, spriteRect.y / texture.height,
            spriteRect.width / texture.width, spriteRect.height / texture.height);
        GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
    }

    private void DrawLocationBanner()
    {
        if (!IsLocationBannerVisible) return;
        var viewport = MultiplayerCameraController.GetPlayerViewport(playerSlot);
        var pixelViewport = new Rect(
            viewport.x * Screen.width,
            (1f - viewport.y - viewport.height) * Screen.height,
            viewport.width * Screen.width,
            viewport.height * Screen.height);
        var virtualWidth = viewport.width < 0.75f ? 160f : 320f;
        const float virtualHeight = 180f;
        var scale = Mathf.Min(pixelViewport.width / virtualWidth, pixelViewport.height / virtualHeight);
        var previousMatrix = GUI.matrix;
        var previousAlignment = GUI.skin.label.alignment;
        var previousFontSize = GUI.skin.label.fontSize;
        var previousFont = GUI.skin.label.font;
        var previousColor = GUI.color;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(
                pixelViewport.x + (pixelViewport.width - virtualWidth * scale) * 0.5f,
                pixelViewport.y + (pixelViewport.height - virtualHeight * scale) * 0.5f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        var width = Mathf.Min(180f, virtualWidth - 16f);
        var banner = new Rect((virtualWidth - width) * 0.5f, 36f, width, 20f);
        GUI.color = Color.black;
        GUI.DrawTexture(banner, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        GUI.skin.label.fontSize = 10;
        // This banner is IMGUI rather than TMP, so it needs its own authored Font
        // reference; TMP's source font is editor-only metadata in a player build.
        GUI.skin.label.font = locationBannerFont != null
            ? locationBannerFont
            : TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.sourceFontFile : null;
        GUI.Label(banner, locationBannerText.ToUpperInvariant());

        GUI.skin.label.alignment = previousAlignment;
        GUI.skin.label.fontSize = previousFontSize;
        GUI.skin.label.font = previousFont;
        GUI.color = previousColor;
        GUI.matrix = previousMatrix;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (locationBannerFont == null)
            locationBannerFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PressStart2P-Regular.ttf");
    }
#endif

    private bool ActionPressed() => PlayerSlotInput.AttackPressed(playerSlot);
    private bool ActionReleased() => PlayerSlotInput.AttackReleased(playerSlot);
    private bool ActionIsHeld() => PlayerSlotInput.AttackHeld(playerSlot);
}
