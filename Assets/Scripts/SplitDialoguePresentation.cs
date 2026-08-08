using UnityEngine;
using UnityEngine.UI;

/// <summary>Gives an authored split-dialogue root its own player-camera Canvas.</summary>
[RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
public sealed class SplitDialoguePresentation : MonoBehaviour
{
    [SerializeField, Range(1, 2)] private int playerSlot = 1;
    private Canvas presentationCanvas;

    private void Awake() => Configure();
    private void OnEnable() => Configure();

    private void LateUpdate()
    {
        if (GameSessionManager.PlayerCount >= 2) Configure();
    }

    private void Configure()
    {
        presentationCanvas ??= GetComponent<Canvas>();
        presentationCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        presentationCanvas.worldCamera = MultiplayerCameraController.GetCameraForPlayer(playerSlot);
        presentationCanvas.overrideSorting = true;
        presentationCanvas.sortingOrder = 1200 + playerSlot;
    }

    public void ConfigurePlayerSlot(int slot) => playerSlot = Mathf.Clamp(slot, 1, 2);
}
