using System.Collections.Generic;
using UnityEngine;

// HighContrastMarkers (added Nov 2026): with Settings > Graphics > High contrast on, bright
// rings make the important things easy to spot: a gold ring around every fly, and a red ring
// on the ground under the bird, snakes and anything else that can catch the frog (the bird's
// ring also shows where it will land when it swoops).
//
// Lord of the rings, pond edition.
public class HighContrastMarkers : MonoBehaviour
{
    public static readonly Color FlyColor = new Color(1f, 0.85f, 0.2f, 0.95f);
    public static readonly Color DangerColor = new Color(1f, 0.25f, 0.2f, 0.95f);
    public const float FlyRingSize = 1.1f;
    public const float DangerRingSize = 2.6f;

    private static HighContrastMarkers instance;
    private static Sprite ringSprite;
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    private GameObject[] dangers = new GameObject[0];
    private float dangerScanAt;

    // How many rings are showing (for the play tests).
    public static int FliesMarked { get; private set; }
    public static int DangersMarked { get; private set; }

    public static void Ensure()
    {
        if (instance != null) return;
        instance = new GameObject("High Contrast Markers").AddComponent<HighContrastMarkers>();
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void LateUpdate()
    {
        int used = 0;
        FliesMarked = DangersMarked = 0;
        GameState game = GameState.Current;
        bool show = GameSettings.HighContrast && game != null && game.IsPlaying && !ClockMode.Active;
        if (show)
        {
            Camera cam = Camera.main;
            GameObject player = GameObject.FindWithTag("Player");
            float groundY = player != null ? player.transform.position.y + 0.08f : 0.08f;

            foreach (GameObject fly in FlySpawner.ActiveFlies)
            {
                if (fly == null || !fly.activeInHierarchy) continue;
                SpriteRenderer r = Ring(used++, FlyColor, FlyRingSize);
                r.transform.position = fly.transform.position;
                // Flies are in the air: their rings face the camera.
                if (cam != null) r.transform.rotation = cam.transform.rotation;
                FliesMarked++;
            }

            if (Time.time >= dangerScanAt)
            {
                dangerScanAt = Time.time + 0.25f;
                dangers = GameObject.FindGameObjectsWithTag("Enemy");
            }
            foreach (GameObject danger in dangers)
            {
                if (danger == null || !danger.activeInHierarchy) continue;
                SpriteRenderer r = Ring(used++, DangerColor, DangerRingSize);
                Vector3 p = danger.transform.position;
                r.transform.position = new Vector3(p.x, groundY, p.z);
                r.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // flat on the ground
                DangersMarked++;
            }
        }
        for (int i = used; i < pool.Count; i++)
        {
            if (pool[i].enabled) pool[i].enabled = false;
        }
    }

    private SpriteRenderer Ring(int index, Color color, float size)
    {
        while (pool.Count <= index)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = RingSprite();
            r.sortingOrder = 50;
            pool.Add(r);
        }
        SpriteRenderer ring = pool[index];
        ring.enabled = true;
        ring.color = color;
        ring.transform.localScale = Vector3.one * size;
        return ring;
    }

    // A thick ring with a dark edge, so it shows on both light and dark ground.
    private static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ring = Mathf.Clamp01((0.1f - Mathf.Abs(r - 0.8f)) * n * 0.5f);        // bright band
                float edge = Mathf.Clamp01((0.16f - Mathf.Abs(r - 0.8f)) * n * 0.5f) - ring; // dark outline
                byte shade = (byte)Mathf.RoundToInt(255f * ring);
                px[y * n + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(ring + edge * 0.8f)));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return ringSprite;
    }
}
