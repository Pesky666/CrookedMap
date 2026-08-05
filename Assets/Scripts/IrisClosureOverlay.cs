using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Canvas-native black overlay with a circular transparent aperture. Because it is a
/// UI Graphic, normal Canvas sibling order determines what draws above it.
/// </summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
public sealed class IrisClosureOverlay : MaskableGraphic
{
    [Range(0f, 1f)] private float closure;
    private Transform focus;
    private Camera worldCamera;
    [SerializeField, Range(12, 96)] private int apertureSegments = 48;

    protected override void Reset()
    {
        base.Reset();
        color = Color.black;
        raycastTarget = false;
    }

    public void SetClosure(float value, Transform target, Camera targetCamera)
    {
        closure = Mathf.Clamp01(value);
        focus = target;
        worldCamera = targetCamera;
        enabled = true;
        SetVerticesDirty();
    }

    public void Hide()
    {
        enabled = false;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect = rectTransform.rect;
        var targetScreen = worldCamera != null && focus != null
            ? worldCamera.WorldToScreenPoint(focus.position)
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 1f);
        var canvas = GetComponentInParent<Canvas>();
        var canvasCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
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
        // Keep the outer ring beyond every UI corner. The Canvas clips this oversized
        // mesh to the rect, avoiding the corner gaps caused by a polygon sampled only
        // at discrete angles around the aperture.
        var outerRadius = maxRadius * 1.1f;
        var segments = Mathf.Max(12, apertureSegments);
        var tint = color;

        for (var index = 0; index < segments; index++)
        {
            var angle = Mathf.PI * 2f * index / segments;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var outer = apertureCentre + direction * outerRadius;
            var inner = apertureCentre + direction * apertureRadius;
            AddVertex(vh, outer, tint);
            AddVertex(vh, inner, tint);
        }

        for (var index = 0; index < segments; index++)
        {
            var next = (index + 1) % segments;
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
}
