using UnityEngine;

// FullScreenBackdrop (added Nov 2026): stretches a menu's dimmed background over the whole
// screen, even though the menu itself sits inside the safe area (SafeAreaFitter.cs).
//
// On a TV the safe area leaves a margin all round, and without this the dimming stopped at
// the margin and drew a visible frame. The buttons and text stay inside the safe area.
[RequireComponent(typeof(RectTransform))]
public class FullScreenBackdrop : MonoBehaviour
{
    private readonly Vector3[] corners = new Vector3[4];

    void LateUpdate()
    {
        var rt = (RectTransform)transform;
        var parent = rt.parent as RectTransform;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (parent == null || canvas == null) return;
        var screen = (RectTransform)canvas.rootCanvas.transform;
        screen.GetWorldCorners(corners);
        Vector2 min = parent.InverseTransformPoint(corners[0]);
        Vector2 max = parent.InverseTransformPoint(corners[2]);
        Rect r = parent.rect;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        Vector2 offMin = min - r.min, offMax = max - r.max;
        if ((rt.offsetMin - offMin).sqrMagnitude > 0.01f) rt.offsetMin = offMin;
        if ((rt.offsetMax - offMax).sqrMagnitude > 0.01f) rt.offsetMax = offMax;
    }
}
