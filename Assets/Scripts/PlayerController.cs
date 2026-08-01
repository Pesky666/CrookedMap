using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class PlayerController : MonoBehaviour
{
    public static IReadOnlyList<PlayerController> Instances => instances;
    private static readonly List<PlayerController> instances = new();

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.4f;
    [SerializeField] private Vector2 minimumPosition = new(-8.2f, -4.15f);
    [SerializeField] private Vector2 maximumPosition = new(8.2f, 4.15f);

    [Header("Combat")]
    [SerializeField] private int maximumHealth = 3;
    [SerializeField] private float attackDistance = 0.85f;
    [SerializeField] private float attackRadius = 0.48f;
    [SerializeField] private float attackActiveTime = 0.14f;
    [SerializeField] private float swordGoneTime = 0.08f;
    [SerializeField] private float recoveryTime = 0.06f;
    [SerializeField] private float contactInvulnerability = 0.8f;
    [SerializeField] private float restartDelay = 1f;
    [SerializeField] private float heartFlashDuration = 0.5f;
    [SerializeField] private float heartFlashInterval = 0.08f;
    [Header("Scene UI")]
    [SerializeField] private GameObject deathPanel;

    private static readonly Color Paper = new(0.94f, 0.92f, 0.82f);
    private const float LocationBannerDurationSeconds = 2.5f;
    private SpriteRenderer bodyRenderer;
    private Rigidbody2D body;
    private CircleCollider2D playerCollider;
    private SpriteRenderer swordRenderer;
    private Sprite idleSprite;
    private Sprite walkA;
    private Sprite walkB;
    private Sprite swordSprite;
    private Sprite swordGoneSprite;
    private Texture2D heartFull;
    private Texture2D heartEmpty;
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
    private float restartAllowedAt;
    private float heartFlashStartedAt;
    private float heartFlashEndsAt;
    private int flashingHeartIndex = -1;
    private bool flashAllHearts;
    private int currentHealth;
    private Vector2 desiredMovement;
    private int playerSlot = 1;
    private PlayerCharacter character = PlayerCharacter.Bronch;
    private string currentLocationId = "default";
    private bool gameplayReady = true;
    private string locationBannerText;
    private float locationBannerUntil;

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public Vector2 Facing => facing;
    public bool IsAttacking => Time.time < swordGoneEndsAt;
    public bool IsInputLocked => inputLocked;
    public int PlayerSlot => playerSlot;
    public PlayerCharacter Character => character;
    public string CurrentLocationId => currentLocationId;
    public InventoryManager Inventory => GetComponent<InventoryManager>();
    public bool IsPlaying => gameplayReady;
    public bool CanAcceptInput => gameplayReady && !inputLocked && !suppressAttackUntilRelease;
    public string LocationBannerText => locationBannerText;
    public float LocationBannerDuration => LocationBannerDurationSeconds;
    public bool IsLocationBannerVisible =>
        gameplayReady && !string.IsNullOrWhiteSpace(locationBannerText) && Time.unscaledTime < locationBannerUntil;

    private void Awake()
    {
        if (!instances.Contains(this)) instances.Add(this);

        idleSprite = Resources.Load<Sprite>("Sprites/Player_base");
        walkA = Resources.Load<Sprite>("Sprites/Player_walk_1");
        walkB = Resources.Load<Sprite>("Sprites/Player_walk_2");
        swordSprite = Resources.Load<Sprite>("Sprites/Sword");
        swordGoneSprite = Resources.Load<Sprite>("Sprites/SwordGone");
        heartFull = Resources.Load<Texture2D>("UI/Heart_full");
        heartEmpty = Resources.Load<Texture2D>("UI/Heart_empty");
        if (heartFull != null) heartFull.filterMode = FilterMode.Point;
        if (heartEmpty != null) heartEmpty.filterMode = FilterMode.Point;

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

        CreateSword();
        IgnoreOtherPlayerCollisions();
        currentHealth = maximumHealth;
        spawnPosition = transform.position;
        BeginHeartFlash(-1, true);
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

    private void Start()
    {
        ResolveDeathUi();
        if (deathPanel != null) deathPanel.SetActive(false);
    }

    private void Update()
    {
        UpdateLocationBannerExpiry(Time.unscaledTime);
        if (!gameplayReady) return;
        if (dead)
        {
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = idleSprite;
            if (Time.time >= restartAllowedAt && ActionPressed()) RestartAfterDeath();
            return;
        }

        UpdateAttackPresentation();

        if (inputLocked)
        {
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = idleSprite;
            actionHeld = false;
            return;
        }

        if (suppressAttackUntilRelease)
        {
            desiredMovement = Vector2.zero;
            if (!ActionReleased()) return;
            suppressAttackUntilRelease = false;
            return;
        }

        if (ActionPressed() && Time.time >= nextAttackAt)
        {
            actionHeld = true;
            actionHeldSince = Time.time;
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = idleSprite;
        }

        if (actionHeld)
        {
            desiredMovement = Vector2.zero;
            bodyRenderer.sprite = idleSprite;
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

        if (bodyRenderer != null && walkA != null)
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
        if (TryResolveCurrentLocation(out var location))
        {
            var padding = playerCollider != null ? (Vector2)playerCollider.bounds.extents : Vector2.zero;
            target = location.ClampWorldPosition(target, padding);
        }
        else
        {
            target.x = Mathf.Clamp(target.x, minimumPosition.x, maximumPosition.x);
            target.y = Mathf.Clamp(target.y, minimumPosition.y, maximumPosition.y);
        }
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
        gameObject.name = selectedCharacter == PlayerCharacter.Bronch ? "BRONCH" : "PIP";
        gameplayReady = true;
        var inventory = GetComponent<InventoryManager>();
        if (inventory != null) inventory.enabled = true;
        suppressAttackUntilRelease = ActionIsHeld();
        if (TryResolveCurrentLocation(out var location)) ShowLocationArrival(location.DisplayName);
    }

    public void PrepareForTitleScreen()
    {
        gameplayReady = false;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        ClearLocationBanner();
        if (swordRenderer != null) swordRenderer.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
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

    public void Teleport(Vector2 position)
    {
        if (body != null) body.position = position;
        else transform.position = position;
    }

    public void TakeDamage(int amount)
    {
        if (dead || amount <= 0 || Time.time < invulnerableUntil) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        BeginHeartFlash(currentHealth, false);
        invulnerableUntil = Time.time + contactInvulnerability;
        if (currentHealth > 0) return;
        Die();
    }

    private void Die()
    {
        dead = true;
        desiredMovement = Vector2.zero;
        actionHeld = false;
        restartAllowedAt = Time.time + restartDelay;
        swordRenderer.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
        ResolveDeathUi();
        if (deathPanel != null) deathPanel.SetActive(true);
    }

    private void RestartAfterDeath()
    {
        currentHealth = maximumHealth;
        BeginHeartFlash(-1, true);
        dead = false;
        suppressAttackUntilRelease = true;
        invulnerableUntil = Time.time + contactInvulnerability;
        if (body != null)
        {
            body.simulated = true;
            body.position = spawnPosition;
        }
        else transform.position = spawnPosition;
        if (deathPanel != null) deathPanel.SetActive(false);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy")) TakeDamage(1);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Enemy")) TakeDamage(1);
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

    private void BeginHeartFlash(int heartIndex, bool allHearts)
    {
        flashingHeartIndex = heartIndex;
        flashAllHearts = allHearts;
        heartFlashStartedAt = Time.time;
        heartFlashEndsAt = Time.time + heartFlashDuration;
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

    private void Attack(float heldFor)
    {
        attackEndsAt = Time.time + attackActiveTime;
        swordGoneEndsAt = attackEndsAt + swordGoneTime;
        nextAttackAt = swordGoneEndsAt + recoveryTime;
        swordRenderer.sprite = swordSprite;
        swordRenderer.enabled = true;
        bodyRenderer.sprite = idleSprite;
        PositionSword();

        var hitPoint = (Vector2)transform.position + facing * attackDistance;
        var hits = Physics2D.OverlapCircleAll(hitPoint, attackRadius);
        var damaged = new HashSet<GameObject>();
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Enemy")) continue;
            var receiver = hit.attachedRigidbody != null ? hit.attachedRigidbody.gameObject : hit.gameObject;
            if (!damaged.Add(receiver)) continue;
            receiver.SendMessage("TakeDamage", 1, SendMessageOptions.DontRequireReceiver);
        }
    }

    private void UpdateAttackPresentation()
    {
        if (Time.time < attackEndsAt)
        {
            bodyRenderer.sprite = idleSprite;
            swordRenderer.sprite = swordSprite;
            swordRenderer.enabled = true;
            return;
        }
        if (Time.time < swordGoneEndsAt)
        {
            bodyRenderer.sprite = idleSprite;
            swordRenderer.sprite = swordGoneSprite;
            swordRenderer.enabled = true;
            return;
        }
        swordRenderer.enabled = false;
    }

    private void CreateSword()
    {
        var sword = new GameObject("Sword");
        sword.transform.SetParent(transform, false);
        swordRenderer = sword.AddComponent<SpriteRenderer>();
        swordRenderer.color = Paper;
        swordRenderer.sortingOrder = 21;
        swordRenderer.enabled = false;
    }

    private void PositionSword()
    {
        var angle = facing == Vector2.right ? 0f
            : facing == Vector2.up ? 90f
            : facing == Vector2.left ? 180f
            : -90f;
        swordRenderer.transform.localRotation = Quaternion.Euler(0, 0, angle);
        swordRenderer.transform.localPosition = facing * 0.62f;
    }

    private void OnGUI()
    {
        if (!gameplayReady) return;
        var scale = Mathf.Min(Screen.width / 320f, Screen.height / 180f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 320 * scale) / 2f, (Screen.height - 180 * scale) / 2f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        GUI.color = new Color(0.055f, 0.055f, 0.05f);
        var hudX = playerSlot == 1 ? 8f : 250f;
        GUI.Box(new Rect(hudX, 8, 62, 22), GUIContent.none);
        GUI.color = Color.white;
        var heartsFlashing = Time.time < heartFlashEndsAt;
        var flashShowsFull = !heartsFlashing ||
            (Mathf.FloorToInt((Time.time - heartFlashStartedAt) / Mathf.Max(0.01f, heartFlashInterval)) & 1) == 0;
        for (var i = 0; i < maximumHealth; i++)
        {
            var showFull = i < currentHealth;
            if (heartsFlashing && flashAllHearts) showFull = flashShowsFull;
            else if (heartsFlashing && i == flashingHeartIndex) showFull = flashShowsFull;
            var heart = showFull ? heartFull : heartEmpty;
            if (heart != null)
                GUI.DrawTexture(new Rect(hudX + 6 + i * 17, 12, 13, 13), heart, ScaleMode.ScaleToFit, true);
        }
        GUI.matrix = previous;
        DrawLocationBanner();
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
        GUI.Label(banner, locationBannerText.ToUpperInvariant());

        GUI.skin.label.alignment = previousAlignment;
        GUI.skin.label.fontSize = previousFontSize;
        GUI.color = previousColor;
        GUI.matrix = previousMatrix;
    }

    private bool ActionPressed() => PlayerSlotInput.AttackPressed(playerSlot);
    private bool ActionReleased() => PlayerSlotInput.AttackReleased(playerSlot);
    private bool ActionIsHeld() => PlayerSlotInput.AttackHeld(playerSlot);
}
