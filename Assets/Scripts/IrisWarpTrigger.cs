using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>An authored 2D trigger that warps an entering player through the shared iris.</summary>
[RequireComponent(typeof(Collider2D))]
public sealed class IrisWarpTrigger : MonoBehaviour
{
    AudioSource _audioSource;
    public AudioClip warpSound;

    [Header("Authored destination")]
    [Tooltip("Arrival marker. If empty, the direct child named WarpToHere is used.")]
    [SerializeField] private Transform destination;

    [Header("Transition")]
    [SerializeField, Min(0.01f)] private float closeSeconds = 0.25f;
    [SerializeField, Min(0.01f)] private float openSeconds = 0.25f;
    [SerializeField, Min(0f)] private float retriggerDelay = 0.35f;

    private readonly HashSet<PlayerController> warpingPlayers = new();
    private readonly Dictionary<PlayerController, float> nextAllowedWarp = new();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        ResolveDestination();

        _audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.IsPlaying || warpingPlayers.Contains(player)) return;
        if (nextAllowedWarp.TryGetValue(player, out var allowedAt) && Time.unscaledTime < allowedAt) return;
        if (!ResolveDestination())
        {
            Debug.LogWarning($"{name}: assign a destination marker or add a direct child named WarpToHere.", this);
            return;
        }
        StartCoroutine(WarpPlayer(player));
    }

    private IEnumerator WarpPlayer(PlayerController player)
    {
        if (warpSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(warpSound);
        }
        else
        { Debug.Log("Warp sound or AudioSource is missing."); }


        warpingPlayers.Add(player);
        player.SetInputLocked(true);
        var iris = IrisClosureOverlay.Instance;
        var camera = MultiplayerCameraController.GetCameraForPlayer(player.PlayerSlot);
        if (iris != null)
        {
            yield return AnimateIris(iris, 0f, 1f, player.transform, camera, closeSeconds);
            player.Teleport(destination.position);
            yield return AnimateIris(iris, 1f, 0f, player.transform, camera, openSeconds);
            iris.Hide();
        }
        else player.Teleport(destination.position);

        nextAllowedWarp[player] = Time.unscaledTime + retriggerDelay;
        player.SetInputLocked(false);
        warpingPlayers.Remove(player);
    }

    private static IEnumerator AnimateIris(IrisClosureOverlay iris, float from, float to,
        Transform focus, Camera camera, float seconds)
    {
        for (var elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
        {
            iris.SetClosure(Mathf.Lerp(from, to, elapsed / seconds), focus, camera);
            yield return null;
        }
        iris.SetClosure(to, focus, camera);
    }

    private bool ResolveDestination()
    {
        if (destination != null) return true;
        foreach (Transform child in transform)
        {
            if (!child.name.Equals("WarpToHere", System.StringComparison.OrdinalIgnoreCase)) continue;
            destination = child;
            return true;
        }
        return false;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        closeSeconds = Mathf.Max(0.01f, closeSeconds);
        openSeconds = Mathf.Max(0.01f, openSeconds);
        retriggerDelay = Mathf.Max(0f, retriggerDelay);
        ResolveDestination();
    }
#endif
}
