using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Canvas-native black overlay with a circular transparent aperture. The authored Canvas
/// uses the target player's camera, whose viewport already supplies split-screen bounds.
/// </summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
public sealed class IrisClosureOverlay : MaskableGraphic
{
    public static IrisClosureOverlay Instance { get; private set; }

    [Range(0f, 1f)] private float closure;
    private Transform focus;
    private Camera worldCamera;
    [SerializeField, Range(12, 96)] private int apertureSegments = 48;

    private Canvas owningCanvas;
    private Camera authoredCanvasCamera;

    // Unity invokes Reset as an editor message. Graphic's Reset is non-virtual, so
    // this deliberately hides it to apply the overlay's authored defaults.
    private new void Reset()
    {
        color = Color.black;
        raycastTarget = false;
    }

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        owningCanvas = GetComponentInParent<Canvas>();
        if (owningCanvas != null) authoredCanvasCamera = owningCanvas.worldCamera;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Instance == this) Instance = null;
    }

    public void SetClosure(float value, Transform target, Camera targetCamera)
    {
        SetClosure(value, target, targetCamera, new Rect(0f, 0f, 1f, 1f));
    }

    public void SetClosure(float value, Transform target, Camera targetCamera, Rect normalizedViewport)
    {
        // A Screen Space - Camera Canvas already uses the assigned camera's viewport.
        // Do not shrink the IRIS RectTransform a second time: that made P1's iris a
        // quarter-screen panel when the main camera was already the left half.
        if (owningCanvas != null && owningCanvas.renderMode == RenderMode.ScreenSpaceCamera && targetCamera != null)
            owningCanvas.worldCamera = targetCamera;
        closure = Mathf.Clamp01(value);
        focus = target;
        worldCamera = targetCamera;
        enabled = true;
        SetVerticesDirty();
    }

    public void Hide()
    {
        enabled = false;
        if (owningCanvas != null && owningCanvas.renderMode == RenderMode.ScreenSpaceCamera)
            owningCanvas.worldCamera = authoredCanvasCamera;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect = rectTransform.rect;
        var targetScreen = worldCamera != null && focus != null
            ? worldCamera.WorldToScreenPoint(focus.position)
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 1f);
        var canvasCamera = owningCanvas != null && owningCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? owningCanvas.worldCamera
            : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, targetScreen, canvasCamera, out var apertureCentre);
        apertureCentre.x = Mathf.Clamp(apertureCentre.x, rect.xMin, rect.xMax);
        apertureCentre.y = Mathf.Clamp(apertureCentre.y, rect.yMin, rect.yMax);

        var maxRadius = Mathf.Max(
            Vector2.Distance(apertureCentre, rect.min),
            Vector2.Distance(apertureCentre, rect.max),
            Vector2.Distance(apertureCentre, new Vector2(rect.xMin, rect.yMax)),
            Vector2.Distance(apertureCentre, new Vector2(rect.xMax, rect.yMin)));
        var apertureRadius = Mathf.Max(0f, maxRadius * (1f - closure));
        var segments = Mathf.Max(12, apertureSegments);
        var tint = color;
        var angles = new List<float>(segments + 4);

        for (var index = 0; index < segments; index++)
            angles.Add(Mathf.PI * 2f * index / segments);

        // Add the four exact corner directions: a simple evenly-sampled outer ring
        // would join across the corners and leave diagonal gaps.
        var corners = new[]
        {
            rect.min,
            new Vector2(rect.xMin, rect.yMax),
            rect.max,
            new Vector2(rect.xMax, rect.yMin)
        };
        foreach (var corner in corners)
        {
            var offset = corner - apertureCentre;
            var angle = Mathf.Atan2(offset.y, offset.x);
            angles.Add(angle < 0f ? angle + Mathf.PI * 2f : angle);
        }
        angles.Sort();

        for (var index = 0; index < angles.Count; index++)
        {
            var angle = angles[index];
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var edgeDistance = DistanceToRectangleEdge(apertureCentre, direction, rect);
            AddVertex(vh, apertureCentre + direction * edgeDistance, tint);
            AddVertex(vh, apertureCentre + direction * Mathf.Min(apertureRadius, edgeDistance), tint);
        }

        for (var index = 0; index < angles.Count; index++)
        {
            var next = (index + 1) % angles.Count;
            var outer = index * 2;
            var inner = outer + 1;
            var nextOuter = next * 2;
            var nextInner = nextOuter + 1;
            vh.AddTriangle(outer, nextOuter, inner);
            vh.AddTriangle(nextOuter, nextInner, inner);
        }
    }

    private static void AddVertex(VertexHelper vh, Vector2 position, Color32 tint)
    {
        var vertex = UIVertex.simpleVert;
        vertex.position = position;
        vertex.color = tint;
        vh.AddVert(vertex);
    }

    private static float DistanceToRectangleEdge(Vector2 centre, Vector2 direction, Rect rect)
    {
        var xDistance = direction.x > 0f
            ? (rect.xMax - centre.x) / direction.x
            : direction.x < 0f ? (rect.xMin - centre.x) / direction.x : float.PositiveInfinity;
        var yDistance = direction.y > 0f
            ? (rect.yMax - centre.y) / direction.y
            : direction.y < 0f ? (rect.yMin - centre.y) / direction.y : float.PositiveInfinity;
        return Mathf.Max(0f, Mathf.Min(xDistance, yDistance));
    }
}
