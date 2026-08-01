using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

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
    private SpriteRenderer bodyRenderer;
    private Rigidbody2D body;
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

    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public Vector2 Facing => facing;
    public bool IsAttacking => Time.time < swordGoneEndsAt;
    public bool IsInputLocked => inputLocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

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

        var playerCollider = GetComponent<CircleCollider2D>();
        playerCollider.radius = 0.32f;
        playerCollider.isTrigger = false;

        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        CreateSword();
        currentHealth = maximumHealth;
        spawnPosition = transform.position;
        BeginHeartFlash(-1, true);
    }

    private void Start()
    {
        ResolveDeathUi();
        if (deathPanel != null) deathPanel.SetActive(false);
    }

    private void Update()
    {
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

        var movement = ReadMovement();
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
        if (body == null) return;
        var target = body.position + desiredMovement * (moveSpeed * Time.fixedDeltaTime);
        target.x = Mathf.Clamp(target.x, minimumPosition.x, maximumPosition.x);
        target.y = Mathf.Clamp(target.y, minimumPosition.y, maximumPosition.y);
        body.MovePosition(target);
    }

    public void SetSpawnPoint(Vector2 position)
    {
        spawnPosition = position;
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
        var scale = Mathf.Min(Screen.width / 320f, Screen.height / 180f);
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 320 * scale) / 2f, (Screen.height - 180 * scale) / 2f),
            Quaternion.identity,
            new Vector3(scale, scale, 1));

        GUI.color = new Color(0.055f, 0.055f, 0.05f);
        GUI.Box(new Rect(8, 8, 62, 22), GUIContent.none);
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
                GUI.DrawTexture(new Rect(14 + i * 17, 12, 13, 13), heart, ScaleMode.ScaleToFit, true);
        }
        GUI.matrix = previous;
    }

    private static Vector2 ReadMovement()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardInput = Vector2.zero;
        if (keyboard != null)
        {
            keyboardInput.x = (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed ? 1 : 0)
                            - (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed ? 1 : 0);
            keyboardInput.y = (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed ? 1 : 0)
                            - (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed ? 1 : 0);
        }
        var gamepad = Gamepad.current;
        if (gamepad == null) return keyboardInput;
        var gamepadInput = gamepad.leftStick.ReadValue();
        var dpadInput = gamepad.dpad.ReadValue();
        if (dpadInput.sqrMagnitude > 0.01f) gamepadInput = dpadInput;
        return gamepadInput.sqrMagnitude > keyboardInput.sqrMagnitude ? gamepadInput : keyboardInput;
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    private static bool ActionPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardPressed = keyboard != null &&
            (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        return keyboardPressed || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    private static bool ActionReleased()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardReleased = keyboard != null &&
            (keyboard.eKey.wasReleasedThisFrame || keyboard.spaceKey.wasReleasedThisFrame);
        return keyboardReleased || (Gamepad.current != null && Gamepad.current.buttonSouth.wasReleasedThisFrame);
#else
        return Input.GetKeyUp(KeyCode.E) || Input.GetKeyUp(KeyCode.Space);
#endif
    }

    private static bool ActionIsHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        var keyboardHeld = keyboard != null && (keyboard.eKey.isPressed || keyboard.spaceKey.isPressed);
        return keyboardHeld || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
#else
        return Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space);
#endif
    }
}
