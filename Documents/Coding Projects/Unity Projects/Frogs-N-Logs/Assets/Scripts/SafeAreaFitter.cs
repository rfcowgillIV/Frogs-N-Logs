using UnityEngine;

// SafeAreaFitter (added Nov 2026): keeps the menus inside the part of the screen that isn't
// covered by a phone's notch, camera hole, rounded corners or home bar. The 3D game still
// fills the whole screen; only the buttons and text move in.
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private Rect applied;
    private Vector2Int appliedSize;

    void Update()
    {
        Rect safe = Screen.safeArea;
        var size = new Vector2Int(Screen.width, Screen.height);
        if (safe == applied && size == appliedSize) return;
        applied = safe;
        appliedSize = size;
        if (size.x <= 0 || size.y <= 0) return;

        // TVs (Nov 2026): some cut off the edges of the picture ("overscan"), so keep menus
        // inside Apple's TV-safe area: 60 points top and bottom, 80 at the sides (of 1920 x 1080).
        if (KeyBindings.IsTV)
        {
            float mx = size.x * (80f / 1920f), my = size.y * (60f / 1080f);
            safe = Rect.MinMaxRect(Mathf.Max(safe.xMin, mx), Mathf.Max(safe.yMin, my),
                                   Mathf.Min(safe.xMax, size.x - mx), Mathf.Min(safe.yMax, size.y - my));
        }

        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
        rt.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
